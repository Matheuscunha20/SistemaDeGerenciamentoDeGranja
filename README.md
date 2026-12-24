# AgroArca

> *Cuide do seu rebanho como um bom pastor.*

[![CI](https://github.com/Matheuscunha20/SistemaDeGerenciamentoDeGranja/actions/workflows/ci.yml/badge.svg)](https://github.com/Matheuscunha20/SistemaDeGerenciamentoDeGranja/actions/workflows/ci.yml)

Sistema web de gestão de propriedades rurais para qualquer criação (bovinos, suínos, aves, ovinos, caprinos, equinos e bubalinos).
Controla o rebanho, a sanidade, a ocupação das instalações, o estoque de alimento e a equipe, com um painel que mostra o que precisa de atenção.

Desenvolvido em **C# / ASP.NET Core 8 MVC**, **Entity Framework Core** e **MySQL**, com arquitetura em camadas e testes automatizados.

---

## Funcionalidades

**Painel**
- Alertas automáticos: vacinas atrasadas, alimento sem estoque ou com estoque baixo, galpões lotados e animais em tratamento
- Ocupação total dos galpões, animais por espécie e estado de saúde do rebanho

**Rebanho**
- Animais com espécie, raça, sexo, idade calculada, peso, galpão e lote
- 7 espécies e cerca de 55 raças comuns já cadastradas; a lista de raças muda conforme a espécie escolhida
- Busca e filtros por espécie, galpão e estado de saúde
- Galpões com controle de capacidade: barra de ocupação e bloqueio de galpão lotado
- Lotes para manejo: adicionar vários animais de uma vez, peso total e médio, encerrar e reabrir

**Sanidade**
- Vacinas com intervalo de reforço e cálculo automático da próxima dose
- Agenda de doses atrasadas e dos próximos dias, com "aplicar dose" em um clique
- Vacinação em grupo (mesma vacina para vários animais, filtrando por espécie, galpão ou lote)
- Ocorrências de saúde (doença, ferimento, tratamento, exame, parto), atualizando o estado do animal

**Estoque de alimento**
- Entradas (compra, ajuste) e saídas (consumo, perda, ajuste) com responsável
- Saldo atual, estoque mínimo, consumo médio diário e previsão de quantos dias o estoque dura
- Gasto com compras e último preço pago
- Não permite estoque negativo

**Equipe**
- Funcionários com validação de CPF (dígitos verificadores), cargos e tempo de casa
- Desligamento e reativação mantendo o histórico

**Financeiro**
- Receitas e despesas com categoria, forma de pagamento e lote (opcional)
- Resumo do período (receitas, despesas e saldo) e totais por categoria
- Períodos prontos (este mês, mês passado, 30 dias, ano) e filtros
- Categorias padrão de fazenda, editáveis
- Contas a pagar e a receber, parcelas mensais e fluxo de caixa com previsão
- Compra no estoque vira despesa; venda de animais (um a um ou do lote) vira receita
- Resultados: recebido x pago dos últimos meses, para onde foi o dinheiro e lucro por lote

**Pesagens e desempenho**
- Histórico de pesagens com gráfico, ganho médio diário (GMD) e pesagem do lote inteiro numa tela
- Peso de venda do lote e previsão da data em que o lote fica pronto
- Consumo de ração por lote e indicadores: custo por animal, custo por kg produzido, conversão alimentar e mortalidade

**Reprodução**
- Coberturas e inseminações, diagnóstico de prenhez em um clique e parto previsto pela gestação da espécie
- Registro do parto com cadastro dos filhotes (mãe, pai, raça e peso ao nascer)
- Genealogia (mãe e pai) e indicadores: taxa de prenhez, partos próximos e nascimentos

**Agenda e avisos**
- Agenda única: vacinas, diagnósticos, partos, lotes no peso de venda, estoque acabando e contas
- Resumo diário por e-mail para dono e gerentes

**Relatórios e controle**
- Relatórios para imprimir/salvar em PDF e baixar em Excel (rebanho, financeiro, sanidade, pesagens, estoque, reprodução)
- Exportar todos os dados da fazenda numa planilha
- Busca geral (animais, lotes, galpões, alimentos, lançamentos, funcionários)
- Histórico de alterações: quem mudou o quê, quando e quais campos

**No campo**
- Modo campo: pesagens e vacinas registradas sem internet, enviadas quando a conexão volta
- Leitura do brinco pela câmera do celular (código de barras ou QR code)

**Para conhecer**
- Demonstração sem cadastro: cada visitante ganha uma fazenda de exemplo, apagada em 24 horas
- Primeiros passos guiados no painel de uma fazenda nova

**Planos**
- Grátis (até 30 animais, só o dono), Produtor e Fazenda, com teste grátis de 14 dias de tudo
- Limites de animais e de pessoas, recursos por plano e tela "Meu plano" com o uso
- Área do administrador para ativar planos (e-mails em `Administracao__Emails`)

**Cobrança recorrente (Asaas)**
- Assinatura mensal por Pix, boleto ou cartão na página de pagamento do Asaas; a primeira fatura vence no fim do teste grátis
- O aviso de pagamento (webhook em `/webhooks/asaas`) ativa o plano por mais um mês, com 5 dias de tolerância; estorno encerra; cancelar mantém até o fim do período pago
- Configuração: `Cobranca__Url` (sandbox ou produção), `Cobranca__ChaveApi` e `Cobranca__TokenWebhook`

**Privacidade (LGPD)**
- Termos de Uso e Política de Privacidade (`/termos` e `/privacidade`), com aceite no cadastro e novo aceite quando a versão muda
- Minha conta > Privacidade e dados: baixar meus dados e excluir a conta (o dono apaga a fazenda inteira)
- Dados do responsável nos documentos: `Empresa__Nome`, `Empresa__Documento`, `Empresa__Cidade` e `Contato__Email`

**Acesso e equipe da fazenda**
- Cada cliente (fazenda) vê apenas os próprios dados
- Três perfis: **Dono** (tudo, inclusive equipe), **Gerente** (opera tudo, menos a equipe) e **Funcionário** (dia a dia, sem excluir e sem alterar cadastros)
- Convite por link (WhatsApp ou como preferir), válido por 7 dias
- O dono muda perfis, remove e reativa acessos e renomeia a fazenda

**Geral**
- Login e cadastro em português, com bloqueio temporário após várias senhas erradas
- Datas e números no padrão brasileiro
- Proteções de exclusão: nada que tenha histórico é apagado por engano

---

## Tecnologias

| Camada | Tecnologia |
|---|---|
| Web | ASP.NET Core 8 MVC, Razor Pages (Identity), Bootstrap 5 |
| Dados | Entity Framework Core 8, Pomelo (MySQL), migrations |
| Banco | MySQL 8 no Docker |
| Autenticação | ASP.NET Core Identity |
| Testes | xUnit, EF Core InMemory |
| CI | GitHub Actions |

---

## Arquitetura

```
SistemaGranja.Domain     Entidades e regras de negócio (Animal, Galpao, Lote, Vacina, Estoque...)
SistemaGranja.Data       AppDbContext, migrations e dados iniciais (espécies, raças, vacinas)
SistemaGranja.Services   Regras de aplicação: saldos, agenda de vacinas, ocupação, painel
SistemaGranja.Web        Controllers, telas (Razor) e configuração
SistemaGranja.Tests      Testes de domínio e de serviços
```

O fluxo é sempre **Controller → Service → AppDbContext**. Os controllers cuidam da tela e da validação do formulário; as regras ficam nos serviços, o que permite testá-las sem subir a aplicação.

---

## Como rodar

**Pré-requisitos:** [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) e [Docker Desktop](https://www.docker.com/products/docker-desktop/).

**1. Clonar o repositório**
```bash
git clone https://github.com/Matheuscunha20/SistemaDeGerenciamentoDeGranja.git
cd SistemaDeGerenciamentoDeGranja
```

**2. Definir a senha do banco**

Copie o arquivo de exemplo e troque a senha dentro dele:
```bash
cp .env.example .env        # no PowerShell: copy .env.example .env
```

**3. Subir o MySQL**
```bash
docker compose up -d
```
O banco fica na porta **3307** para não conflitar com outro MySQL instalado.

**4. Informar a conexão ao sistema** (use a mesma senha do `.env`)
```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3307;Database=SistemaGranjaDB;Uid=root;Pwd=SUA_SENHA;" --project SistemaGranja.Web
```
A senha fica no *User Secrets* da sua máquina, fora do código.

**5. Rodar**
```bash
dotnet run --project SistemaGranja.Web
```
Ou abra o `SistemaGranjaSol.sln` no Visual Studio e aperte **F5**.

Na primeira execução, o sistema cria as tabelas e cadastra espécies, raças e vacinas comuns. Depois é só **criar uma conta** e entrar.

---

## Colocar no ar (produção)

O sistema roda em container Docker (`Dockerfile`). Para subir tudo (sistema + MySQL) num servidor:

```bash
cp .env.example .env        # e troque as senhas
docker compose -f docker-compose.producao.yml up -d --build
```

O sistema fica na porta **8080**. O HTTPS é feito por um proxy na frente (Caddy, Nginx ou a própria plataforma de hospedagem).

| Variável de ambiente | Para que serve |
|---|---|
| `ConnectionStrings__DefaultConnection` | Conexão com o MySQL (obrigatória) |
| `Email__Servidor`, `Email__Porta`, `Email__Usuario`, `Email__Senha`, `Email__Remetente` | Envio de e-mails (confirmação, esqueci a senha, convite) |
| `DataProtection__Pasta` | Opcional: guarda as chaves de login numa pasta (padrão: no banco de dados) |
| `Proxy__ConfiarEmCabecalhos` | `true` atrás de proxy que cuida do HTTPS |
| `Banco__AplicarMigracoesAoIniciar` | `true` (padrão): atualiza o banco ao iniciar |

- **`/saude`**: responde `200` quando o sistema e o banco estão bem (usado pela hospedagem e pelo monitoramento).
- **Logs**: uma linha por evento, com data e hora, na saída do container (`docker compose logs app`).
- **Segurança**: cookies só por HTTPS, cabeçalhos de proteção, limite de 10 tentativas por minuto no login e no cadastro.
- O GitHub Actions monta a imagem e sobe o sistema com MySQL a cada mudança, conferindo se as páginas abrem.

### Portfólio grátis (Render + TiDB Cloud)

- **Render** (plano Free) roda o `Dockerfile`; a configuração está em `render.yaml` (Blueprint).
- **TiDB Cloud Starter** é o banco grátis, compatível com MySQL. Conexão: `Server=<host>;Port=4000;Database=AgroArcaDB;User=<usuario>;Password=<senha>;SslMode=VerifyFull;`
- O plano grátis do Render "dorme" após 15 minutos sem acesso; o primeiro acesso depois disso leva cerca de 1 minuto.
- O CI sobe o sistema com um TiDB de verdade e cria uma conta de teste a cada mudança.

### Publicação automática (servidor próprio)

- `deploy/preparar-servidor.sh`: prepara um Ubuntu novo (Docker, firewall, swap, atualizações de segurança, usuário `deploy`, senhas do banco) em um único comando.
- `deploy/docker-compose.servidor.yml` + `deploy/Caddyfile`: sistema, MySQL e Caddy (HTTPS automático com Let's Encrypt).
- `.github/workflows/publicar.yml`: quando o CI passa na `master`, monta a imagem, envia para o GitHub Container Registry e atualiza o servidor, conferindo `/saude`. Precisa dos segredos `SERVIDOR_IP` e `SERVIDOR_CHAVE_SSH`.
- Sem domínio ainda, o sistema fica em `https://<ip-com-traços>.sslip.io`.

### Backups, monitoramento e e-mails

- **Despertador e alerta** (`.github/workflows/despertador.yml`): acessa `/saude` a cada 10 minutos, das 6h às 22h, para o Render grátis não "dormir" no horário de uso. Se o sistema não responder, o GitHub manda um e-mail avisando. Para ligar, crie a *variável* `ENDERECO_DO_SITE` (ex.: `https://agroarca.onrender.com`).
- **Backup diário** (`.github/workflows/backup.yml`): todo dia às 3h gera uma cópia do banco, compactada e **criptografada**, guardada por 30 dias em *Actions → Backup do banco → Artifacts*. Precisa dos *segredos* `BANCO_HOST`, `BANCO_PORTA`, `BANCO_USUARIO`, `BANCO_SENHA`, `BANCO_NOME` e `BACKUP_SENHA`. Para abrir um backup:
  ```bash
  openssl enc -d -aes-256-cbc -pbkdf2 -iter 200000 -in arquivo.sql.gz.enc -out arquivo.sql.gz
  gunzip arquivo.sql.gz   # gera o .sql para importar no MySQL
  ```
- **E-mails com Brevo** (grátis até 300 e-mails por dia): no Render, preencha `Email__Servidor=smtp-relay.brevo.com`, `Email__Usuario` (o login SMTP do Brevo), `Email__Senha` (a chave SMTP) e `Email__Remetente` (o e-mail verificado como remetente).

## Testes

```bash
dotnet test
```

Os testes rodam com um banco em memória, sem precisar do MySQL. Eles cobrem:
- Validação de CPF, idade dos animais e tempo de casa dos funcionários
- Cálculo de saldo, consumo médio e estoque baixo
- Agenda de vacinas (dose atrasada some quando o reforço é aplicado)
- Ocupação de galpões, movimentação de lotes e proteções de exclusão
- Dados iniciais que não se duplicam

A cada push e pull request, o GitHub Actions compila o projeto e roda todos os testes.

---

## Autor

**Matheus Pereira da Silva Cunha**
Estudante de Engenharia de Computação (UNIVESP)

[LinkedIn](https://linkedin.com/in/matheus-cunha-dev) · [GitHub](https://github.com/Matheuscunha20)
