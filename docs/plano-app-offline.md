# Fase 6 — App AgroArca offline e na Play Store

**Objetivo:** o AgroArca inteiro funcionando **sem internet** num app de Android publicado na Play Store, sincronizando sozinho quando a conexão volta. A versão web (computador) continua existindo.

Atualizado em: 23/12/2026

---

## Como vai funcionar

```
 Celular (app)                                   Servidor (o AgroArca de hoje)
 ┌──────────────────────────────┐               ┌────────────────────────────────┐
 │ Telas (Blazor, em C#)        │               │ Site (telas atuais, computador)│
 │ Banco no celular (SQLite)    │  sincroniza   │ API do app (login + sincronia) │
 │ Regras (GMD, custos, agenda) │ ◄───────────► │ Regras (mesmo código C#)       │
 │ Fila de alterações offline   │  quando há    │ Banco (MySQL / TiDB)           │
 └──────────────────────────────┘   internet    └────────────────────────────────┘
```

- **Tudo em C#/.NET**: app com **.NET MAUI + Blazor Hybrid**; as regras de negócio (domínio e serviços) são as mesmas do servidor.
- **Banco no celular**: SQLite com os dados da fazenda (alguns milhares de registros cabem com folga).
- **Sincronização**:
  - cada registro tem um **Uid** (identificador único criado em qualquer lugar, até offline) além do Id do servidor;
  - **AtualizadoEm** diz o que mudou desde a última sincronização;
  - exclusões viram **avisos de exclusão** para os outros aparelhos.
- **Conflitos** (duas pessoas mudam a mesma coisa offline):
  - vale a **última alteração**, e tudo fica no **histórico de alterações**;
  - pesagens, vacinas e ocorrências só **somam** registros, então nunca entram em conflito.
- **Precisam de internet** (abrem no navegador a partir do app): relatórios em PDF/Excel, assinatura/pagamento, convites da equipe.
- **Play Store**: o app **não vende** dentro dele; a assinatura é feita pelo site (Asaas). Assim não há a taxa do Google.

## Etapas (código, eu faço)

| # | Etapa | Situação |
|---|---|---|
| 1 | **Base da sincronização**: Uid, data da última alteração e avisos de exclusão em todos os registros da fazenda | ✅ feita |
| 2 | **API do app**: login por token, baixar alterações, enviar alterações (com as mesmas regras de permissão e de plano) | a fazer |
| 3 | **Projeto do app**: solução MAUI + Blazor para Android, banco SQLite no celular, build do APK no GitHub | a fazer |
| 4 | **Motor de sincronização no app**: primeira carga, fila offline, envio automático, conflitos | a fazer |
| 5 | **Telas do campo**: animais (lista e ficha), pesagem (individual e do lote), vacina (individual e em grupo), saúde, leitor de brinco pela câmera | a fazer |
| 6 | **Reprodução e nascimentos** | a fazer |
| 7 | **Lotes, galpões, estoque e consumo de ração** | a fazer |
| 8 | **Painel e agenda offline + lembretes no celular** (notificações) | a fazer |
| 9 | **Financeiro offline**: lançamentos, contas a pagar e receber, fluxo de caixa, resultados | a fazer |
| 10 | **Conta, equipe e configurações no app**; atalhos para o que é só online | a fazer |
| 11 | **Teste pesado**: fazenda com 3.000 animais, dias em modo avião, dois celulares ao mesmo tempo | a fazer |
| 12 | **Preparação para a Play Store**: ícone, telas da loja, assinatura do app, versão AAB gerada no GitHub | a fazer |
| 13 | **Lançamento**: teste fechado e publicação | a fazer |

Cada etapa vira um PR testado pelo GitHub. Você dá `git pull` e testa.

## Tarefas suas (uma de cada vez, com passo a passo)

1. **Asaas sandbox**: criar a conta, colocar a chave no Render, configurar o aviso de pagamento e fazer o teste de ponta a ponta.
2. **Servidor Hostinger (KVM 2)**: contratar e deixar pronto para vários projetos. O app precisa do servidor sempre acordado.
3. **Domínio** (ex.: agroarca.com.br).
4. **Backup diário, despertador e e-mails (Brevo)**: configurar no GitHub e no Render.
5. **Conta de desenvolvedor Google Play** (US$ 25, pagos uma vez).
6. **Testadores**: o Google exige que contas pessoais novas façam um **teste fechado com pelo menos 12 pessoas por 14 dias** antes de publicar (regra atual; confirmamos na hora). Vá juntando produtores, amigos e família com Android.
7. **CNPJ/MEI e revisão dos Termos por um advogado**, antes de cobrar de verdade.

## Custos previstos

| Item | Valor |
|---|---|
| Servidor (Hostinger KVM 2) | ~R$ 40 a 60/mês (serve para vários projetos) |
| Domínio .com.br | ~R$ 40/ano |
| Google Play | US$ 25, uma vez |
| Apple (iPhone, se um dia quiser) | US$ 99/ano |
| TiDB, Brevo, GitHub | grátis no começo |
| Asaas | só taxa por pagamento recebido |

## Riscos e cuidados

- **Sincronização** é a parte delicada. Por isso a etapa 11 é inteira de testes com modo avião e vários aparelhos.
- **Permissões offline**: o funcionário continua sem ver o financeiro no app (os dados dele nem são baixados).
- **Celular perdido**: o dono pode tirar o acesso da pessoa na Equipe; o app apaga os dados locais no próximo contato com o servidor.
- **Tamanho dos dados**: fotos não entram no banco do celular (o sistema não tem fotos hoje).
