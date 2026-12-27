# RFC 0001: nuvem

- **Status:** Aceito (usuário, 2026-12-25)
- **Contexto:** Fase 3 pede API Gateway, function serverless, Kubernetes gerenciado, banco gerenciado, CI/CD com deploy em homologação e produção, sem custo para o aluno.

## Proposta

**Azure, assinatura Azure for Students, região `brazilsouth`.** O crédito em 2026-12-25 era de R$ 583,12, sem cartão de crédito.

| Peça | Serviço |
|---|---|
| Kubernetes | AKS no tier Free (control plane grátis), 1 a 2 nós `Standard_B2s` |
| Serverless | Azure Functions Flex Consumption (.NET 10 isolated) |
| Gateway | API Management Consumption (1 milhão de chamadas grátis por mês) |
| Banco | Azure SQL free offer (serverless, até 10 bancos por assinatura) |
| Segredos | Key Vault |

## Alternativas

- **AWS Academy Learner Lab:** testado na Fase 2, sem sucesso. Não permite criar IAM role nem OIDC com o GitHub, e o RDS do lab não oferece SQL Server.
- **GCP / outra conta paga:** exigiria cartão de crédito e trocaria o motor do banco (SQL Server, usado desde a Fase 1).
- **Tudo local (k3d) com gateway e function emulados:** o enunciado pede deploy automático em homologação e produção e uptime monitorado, o que pede um ambiente público.

## Restrições que moldaram as outras decisões

- Cota de **6 vCPUs regionais e 4 por família**. Daí um cluster só ([ADR 0003](../adr/0003-ambientes-no-mesmo-cluster.md)) e o máximo de 2 nós de 2 vCPUs ([ADR 0002](../adr/0002-escala.md)).
- O crédito acaba. A infraestrutura sobe só para integrar, ensaiar e gravar, e todo pipeline de Terraform tem `destroy` manual.
- O custo dominante são os nós do AKS (cerca de R$ 25 por dia com 1 nó, estimativa de 2026-12-25).
