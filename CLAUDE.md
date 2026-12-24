# CLAUDE.md

Bot de Telegram para gerenciar medicamentos (quantidade de comprimidos e horários). .NET 8, EF Core, PostgreSQL.

## Diretrizes

- **Não faça commits.** Deixe as alterações no working tree para o usuário revisar e commitar.
- **Adicione testes para cada feature nova sempre que possível.** Se não for viável testar, diga o motivo.
- **Pergunte antes de alterar algo importante**, e só prossiga após a confirmação:
  - adicionar ou excluir packages;
  - mudar o core do bot: `TelegramBotService`, `CommandExtraction`, `Worker` ou `Program`.

## Comandos

```bash
dotnet build Medicines.sln
dotnet test Medicines.sln
dotnet test Medicines.sln --filter "FullyQualifiedName~CommandExtractionTest"   # uma classe de teste
docker compose up --build   # bot + Postgres; requer .env (ver .env-example)
```

## Arquitetura

Fluxo de uma mensagem: `TelegramBotService.OnMessage` → `CommandExtraction.Extract` (texto → record `Command`) → handler em `TelegramBotService` → `MedicinesService` / `UserService` → `IRepositoryManager` → `RepositoryContext`.

- O `Worker` apenas resolve `ITelegramBotService`; os eventos do bot são registrados no construtor de `TelegramBotService`.
- Texto que não corresponde a nenhum comando vira `UnknownCommand`, nunca uma exceção.
- Os services retornam `Result<TValue, TError>` com um código de `Enums/`; os tradutores em `Utils/` convertem o código em mensagem para o usuário.
- As migrations são aplicadas automaticamente na inicialização (`Program.cs`).

Um comando novo envolve: record em `Commands/`, regex em `CommandExtraction`, handler e `switch` em `TelegramBotService`, texto do `/help` e a lista de comandos do `README.md`.

## Convenções

- Mensagens ao usuário do bot em português; código e logs em inglês.
- Testes em `MedicinesTests/` com xUnit e Moq, simulando `IRepositoryManager` (sem banco real). Cubra casos de sucesso e de falha.
