# Navalha & Cia

Agendamento e fila para barbearia em C# / .NET 10. O plano completo está em [ROADMAP.md](ROADMAP.md) e as telas em `prototipo/`.

## O que já funciona

| Rota | Quem acessa | O que faz |
|---|---|---|
| `POST /api/auth/registrar` | qualquer pessoa | cria uma conta de cliente |
| `POST /api/auth/login` | qualquer pessoa | devolve o token JWT |
| `GET /api/auth/eu` | quem está logado | mostra os dados do usuário |
| `GET /api/admin/acesso` | administrador | confirma o papel de admin |
| `GET /api/servicos` | qualquer pessoa | lista os serviços |
| `GET /api/horarios-livres?servicoId=&data=` | qualquer pessoa | horários livres do dia |
| `POST /api/agendamentos` | quem está logado | marca um horário |
| `GET /api/agendamentos/meus` | quem está logado | lista os próprios horários |
| `DELETE /api/agendamentos/{id}` | dono do horário | cancela até 30 minutos antes |
| `GET /api/fila` | qualquer pessoa | tamanho da fila e, para quem está logado, a própria ficha |
| `GET /api/admin/painel` | administrador | cadeira, fila, agenda e faturamento do dia |
| `POST /api/admin/fila/chamar-proximo` | administrador | conclui o atendimento e chama o próximo |
| `POST /api/admin/agendamentos/{id}/falta` | administrador | marca falta |
| `/hubs/fila` (SignalR) | qualquer pessoa | avisa as telas quando a fila muda |

A barbearia atende com um barbeiro: dois horários ativos nunca se sobrepõem (a regra também é travada no PostgreSQL) e só são oferecidos horários dentro do expediente. Cada cliente pode ter até 3 horários em aberto.

Cinco senhas erradas seguidas bloqueiam a conta por 10 minutos.

## Como rodar

Precisa do SDK do .NET 10 e de um PostgreSQL. Segredos ficam fora do repositório:

```powershell
dotnet user-secrets set "ConnectionStrings:Padrao" "Host=localhost;Database=barbearia;Username=SEU_USUARIO;Password=SUA_SENHA" --project src/BarbeariaApp.Api
dotnet user-secrets set "Jwt:Chave" "uma-chave-aleatoria-com-32-caracteres-ou-mais" --project src/BarbeariaApp.Api
dotnet user-secrets set "Admin:Email" "admin@exemplo.com" --project src/BarbeariaApp.Api
dotnet user-secrets set "Admin:Senha" "uma-senha-forte-1" --project src/BarbeariaApp.Api
dotnet run --project src/BarbeariaApp.Api
```

As tabelas são criadas na primeira execução. O site (Blazor, com entrar e cadastrar) fica em `http://localhost:5223` e a documentação interativa em `http://localhost:5223/swagger`.

## Testes

```powershell
dotnet test
```

Os testes usam SQLite em memória e não precisam de PostgreSQL.
