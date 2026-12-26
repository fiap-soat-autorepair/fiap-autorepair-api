#!/usr/bin/env bash
# Prepara o namespace de um ambiente da Azure antes do "kubectl apply -k" (ticket 52):
# - Secret "api-secrets": connection string do usuário da API, chaves do JWT e do webhook e,
#   se existirem, endpoint e cabeçalho do export OTLP (New Relic);
# - Secret "db-admin": variáveis SQLCMD* do login de administrador, usadas só pelo Job do schema;
# - ConfigMap "db-scripts": db/init.sql e db/seed-demo.sql (fonte única do schema, sem cópia em k8s/).
# Tudo sai do Key Vault compartilhado; nenhum valor é impresso.
# Variáveis esperadas: KEY_VAULT_NAME, ENVIRONMENT (hom|prod), NAMESPACE.
set -euo pipefail

secret() {
  az keyvault secret show --vault-name "$KEY_VAULT_NAME" --name "$1" --query value -o tsv
}

optional_secret() {
  az keyvault secret show --vault-name "$KEY_VAULT_NAME" --name "$1" --query value -o tsv 2>/dev/null || true
}

mask() {
  if [[ -n "${GITHUB_ACTIONS:-}" && -n "$1" ]]; then
    echo "::add-mask::$1"
  fi
}

# Valor de uma chave numa connection string ADO.NET ("Chave=valor;...").
field() {
  local connection_string="$1" key="$2"
  tr ';' '\n' <<< "$connection_string" | sed -n "s/^${key}=//p" | head -n 1
}

api_connection=$(secret "${ENVIRONMENT}-sql-api-connection-string")
admin_connection=$(secret "${ENVIRONMENT}-sql-admin-connection-string")
jwt_key=$(secret "${ENVIRONMENT}-jwt-secret-key")
webhook_key=$(secret "${ENVIRONMENT}-webhook-api-key")
otlp_endpoint=$(optional_secret "otel-exporter-otlp-endpoint")
otlp_headers=$(optional_secret "otel-exporter-otlp-headers")
for value in "$api_connection" "$admin_connection" "$jwt_key" "$webhook_key" "$otlp_headers"; do
  mask "$value"
done

admin_server=$(field "$admin_connection" "Server")
admin_database=$(field "$admin_connection" "Database")
admin_user=$(field "$admin_connection" "User Id")
admin_password=$(field "$admin_connection" "Password")
mask "$admin_password"

kubectl create namespace "$NAMESPACE" --dry-run=client -o yaml | kubectl apply -f -

api_secret_args=(
  --from-literal="ConnectionStrings__DefaultConnection=${api_connection}"
  --from-literal="Jwt__SecretKey=${jwt_key}"
  --from-literal="Webhooks__ApiKey=${webhook_key}"
)
if [[ -n "$otlp_endpoint" && -n "$otlp_headers" ]]; then
  api_secret_args+=(
    --from-literal="OTEL_EXPORTER_OTLP_ENDPOINT=${otlp_endpoint}"
    --from-literal="OTEL_EXPORTER_OTLP_HEADERS=${otlp_headers}"
    --from-literal="OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf"
  )
fi

kubectl -n "$NAMESPACE" create secret generic api-secrets "${api_secret_args[@]}" \
  --dry-run=client -o yaml | kubectl apply -f -

kubectl -n "$NAMESPACE" create secret generic db-admin \
  --from-literal="SQLCMDSERVER=${admin_server}" \
  --from-literal="SQLCMDDBNAME=${admin_database}" \
  --from-literal="SQLCMDUSER=${admin_user}" \
  --from-literal="SQLCMDPASSWORD=${admin_password}" \
  --dry-run=client -o yaml | kubectl apply -f -

kubectl -n "$NAMESPACE" create configmap db-scripts \
  --from-file=init.sql=db/init.sql \
  --from-file=seed-demo.sql=db/seed-demo.sql \
  --dry-run=client -o yaml | kubectl apply -f -

echo "Namespace $NAMESPACE preparado."
