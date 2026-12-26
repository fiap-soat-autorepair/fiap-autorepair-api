# ADR 0002: escala (HPA + autoscaler de nós)

- **Status:** Aceito (refinamento, 2026-12-25). O tamanho de VM é proposta do assistente.

## Decisão

- **Pods:** HPA na API desde a Fase 2, por CPU, sobre os requests do Deployment (100m de CPU, 256Mi de memória).
- **Nós:** autoscaler do AKS de **1 a 2 nós `Standard_B2s`** (2 vCPUs, 4 GB). Quando o HPA pede pods que não cabem, o autoscaler sobe o segundo nó, e o desliga quando sobra.
- **Function:** escala sozinha no Flex Consumption, com teto de 5 instâncias (ver a decisão 10 do README da function).

## Por quê

A Fase 2 rodava k3s numa VM só, e o HPA escalava pods mas não máquinas. O enunciado da Fase 3 pede escalabilidade, e o AKS resolve a outra metade sem custo de control plane (tier Free). O teto de 2 nós vem da cota de 4 vCPUs por família de VM.

## Alternativas descartadas

- **Nós maiores (`D2s_v5`) e fixos:** CPU constante (sem crédito de burst da série B), por cerca do dobro do preço, sem escalar.
- **KEDA ou escala por requisições:** a API é CPU-bound o bastante para o HPA por CPU, e o KEDA seria mais um componente no cluster.
- **Virtual nodes (ACI):** exigem Azure CNI com sub-rede dedicada e cobram por pod. Seria complexidade para picos que o desafio não tem.

## Consequências

VMs da série B acumulam crédito de CPU e ficam lentas sob carga contínua. Um teste de carga longo pode mostrar esse limite. É aceitável num projeto acadêmico, e fica registrado aqui para não ser confundido com um problema da aplicação.
