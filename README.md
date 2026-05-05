# Gestao de Ordens de Servico

Aplicacao desktop em `Windows Forms` para gestao de ordens de servico com `PostgreSQL`, `Npgsql`, controle transacional, concorrencia otimista e relatorio gerencial em `ReportViewer`.

## Arquitetura adotada

Solucao organizada em seis projetos:

- `DeMaria.OsManager.WinForms`: UI, composicao da aplicacao e `ReportViewer`
- `DeMaria.OsManager.Services`: regras de negocio, validacoes e orquestracao
- `DeMaria.OsManager.Repositories`: acesso a dados com `NpgsqlConnection` e `NpgsqlCommand`
- `DeMaria.OsManager.Entities`: entidades e DTOs
- `DeMaria.OsManager.Infra`: conexao, log em arquivo, configuracao e serializacao JSON
- `DeMaria.OsManager.Tests`: testes unitarios das regras puras

Separacao aplicada:

- regras ficam em `Services`
- `Repositories` nao concentram regra de negocio
- validacoes centrais foram extraidas para classes puras e testaveis
- excecoes tecnicas sao registradas em arquivo
- mensagens amigaveis sao apresentadas na UI

## Decisoes tecnicas

- Persistencia sem ORM, apenas `Npgsql` com parametros nomeados.
- `OrdemServico` salva em transacao unica cobrindo cabecalho, itens, historico e auditoria.
- Listagens usam `LIMIT/OFFSET` e nao carregam itens na grid principal.
- Itens sao carregados apenas ao abrir a OS para edicao.
- Auditoria em `jsonb` para snapshot de status, itens e valor total.
- `ReportViewer` usa objeto de projecao (`WorkOrderReportRow`) como fonte do relatorio.
- Regras de validacao e calculo foram extraidas para:
  - `CustomerRules`
  - `ServiceCatalogRules`
  - `WorkOrderRules`
  - `ReportSummaryBuilder`

## Estrategia de concorrencia

Foi adotada concorrencia otimista com o campo `versao` da tabela `ordem_servico`.

Fluxo:

1. A OS e carregada com a versao atual.
2. No `UPDATE`, o `WHERE` exige `id` e `versao`.
3. O banco incrementa `versao = versao + 1`.
4. Se `ExecuteNonQuery()` retornar `0`, a aplicacao dispara erro de concorrencia para o usuario.

Isso impede sobrescrita silenciosa quando dois usuarios editam a mesma OS.

## Como rodar

1. Crie o banco PostgreSQL.
2. Execute o script [schema.sql](/c:/Users/Luis%20Guilherme/Desktop/DeMaria/database/schema.sql).
3. Ajuste a connection string em [App.config](/c:/Users/Luis%20Guilherme/Desktop/DeMaria/DeMaria.OsManager.WinForms/App.config).
4. Abra a solution `DeMaria.OsManager.sln` no Visual Studio em Windows.
5. Restaure os pacotes NuGet e compile a solucao.

## String de conexao exemplo

```ini
Host=localhost;Port=5432;Database=osmanager;Username=postgres;Password=postgres
```

## Testes

Foi adicionado um projeto de testes unitarios:

- `DeMaria.OsManager.Tests`

Escopo atual dos testes:

- validacao e normalizacao de cliente
- validacao de servico
- calculo e preparacao de OS
- consolidacao do resumo do relatorio

Como rodar:

```powershell
dotnet test .\DeMaria.OsManager.Tests\DeMaria.OsManager.Tests.csproj
```

Observacoes:

- os testes usam `net462` apenas no projeto de teste, porque o runner do `xUnit` via `dotnet test` exige esse alvo minimo
- a aplicacao principal continua em `net46`
- hoje existem `10` testes automatizados cobrindo as regras puras mais importantes

## Relatorio

Arquivo do layout:

- [WorkOrdersByClient.rdlc](/c:/Users/Luis%20Guilherme/Desktop/DeMaria/DeMaria.OsManager.WinForms/Reports/WorkOrdersByClient.rdlc)

Ponto onde o relatorio e alimentado:

- [MainForm.cs](/c:/Users/Luis%20Guilherme/Desktop/DeMaria/DeMaria.OsManager.WinForms/MainForm.cs)
  Metodo `LoadReport()`

Consulta que abastece o relatorio:

- [ReportRepository.cs](/c:/Users/Luis%20Guilherme/Desktop/DeMaria/DeMaria.OsManager.Repositories/ReportRepository.cs)

Como editar o layout:

1. No Visual Studio, abra o arquivo `.rdlc`.
2. Se o designer visual nao abrir, instale a extensao `Microsoft RDLC Report Designer`.
3. Edite colunas, textos, agrupamentos, totais e alinhamentos no designer.
4. Salve o `.rdlc` e rode a aplicacao novamente.

Responsabilidade de cada ponto:

- `WorkOrdersByClient.rdlc`: layout visual, tabelas, grupos, textos e subtotal
- `MainForm.LoadReport()`: `DataSource`, parametros e formatacao dos totais
- `ReportRepository.cs`: SQL, filtros e forma dos dados entregues ao relatorio

## Observacoes de ambiente

- O projeto foi configurado para a stack pedida: `Windows Forms`, `.NET Framework`, `PostgreSQL`, `Npgsql` e `ReportViewer`.
- Para preservar compatibilidade com `.NET Framework 4.6`, foi usada a linha `Npgsql 3.2.7`, que compila com `net46` mas gera alerta de vulnerabilidade no restore.
- O pacote do `ReportViewer` resolve `Microsoft.SqlServer.Types` na versao `14.0.314.76`, o que gera um aviso de restore mas nao impediu a compilacao.
- Se o `bin` ou `obj` estiverem bloqueados pelo Visual Studio, compile a UI com a aplicacao fechada ou redirecione a saida para outra pasta.
