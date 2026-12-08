# Navalha & Cia

Agendamento e fila ao vivo para barbearia em C# / .NET 10: o cliente marca o horário e acompanha a vez pelo celular, e o barbeiro chama o próximo pelo painel. O plano completo está em [ROADMAP.md](ROADMAP.md).

![Tela inicial com os serviços](docs/telas/inicio.webp)

<table>
  <tr>
    <td><img src="docs/telas/entrar.webp" alt="Entrar com e-mail ou com o Google" width="260"></td>
    <td><img src="docs/telas/agendar.webp" alt="Escolha do dia e do horário" width="260"></td>
    <td><img src="docs/telas/fila.webp" alt="Ficha da fila ao vivo" width="260"></td>
  </tr>
  <tr>
    <td align="center">Entrar com e-mail ou Google</td>
    <td align="center">Só aparecem horários livres</td>
    <td align="center">A ficha atualiza sozinha</td>
  </tr>
</table>

![Painel do administrador com a cadeira, o caixa e a agenda do dia](docs/telas/painel.webp)

Os nomes e horários das capturas são dados de demonstração.

<img src="docs/telas/abertura.webp" alt="Abertura: o poste de barbeiro gira, deita e vira a faixa do cabeçalho" width="260" align="right">

**Movimento.** Na primeira visita da sessão, um poste de barbeiro gira, deita e vira a faixa do cabeçalho enquanto o sistema carrega. A ficha da fila gira como um contador quando a posição muda, e os números do painel sobem até o valor. Tudo segue a preferência de movimento reduzido do sistema; o rodapé tem o botão "Ligar movimento" e o link "Rever abertura". Sem JavaScript, nada fica escondido.

<br clear="right">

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

Precisa do SDK do .NET 10 e de um PostgreSQL. O script pede a senha do banco, gera as chaves e grava tudo em um arquivo que fica fora do git:

```powershell
./configurar.ps1
```

```powershell
dotnet run --project src/BarbeariaApp.Api
```

As tabelas são criadas na primeira execução. O site (Blazor, com entrar e cadastrar) fica em `http://localhost:5223` e a documentação interativa em `http://localhost:5223/swagger`.

## Entrar com Google (opcional)

Crie no Google Cloud um cliente OAuth do tipo "Aplicativo da Web", com `http://localhost` e `http://localhost:5223` em "Origens JavaScript autorizadas", e informe o Client ID:

```powershell
./configurar.ps1 -GoogleClientId "SEU_ID.apps.googleusercontent.com" -EmailDono "dono@exemplo.com"
```

Sem o Client ID o botão não aparece. O e-mail informado em `-EmailDono` entra pelo Google como administrador; os outros administradores entram só com senha.

## Segurança

- **Senhas e chaves** ficam fora do repositório: em `appsettings.segredos.local.json` (ignorado pelo git) no computador de desenvolvimento e em variáveis de ambiente no servidor.
- **Login:** senhas com hash do ASP.NET Identity, bloqueio de 10 minutos após 5 erros e limite de 10 tentativas por minuto por IP (cadastro, login e Google).
- **Sessões:** o token JWT (HS256, 8 horas) leva um resumo do carimbo de segurança da conta. "Sair" encerra a sessão em todos os aparelhos, e os papéis são conferidos no banco a cada pedido, então um administrador removido perde o acesso na hora.
- **Google:** o token do Google é validado no servidor (assinatura, validade e Client ID). Se alguém tiver criado uma conta com o e-mail de outra pessoa, a senha e as sessões dessa conta são derrubadas quando o dono verdadeiro entra pelo Google.
- **Permissões:** o cadastro público sempre cria um cliente; o administrador nasce da configuração do servidor. Cada cliente só vê e cancela os próprios horários, e a fila pública não mostra nomes.
- **Navegador:** Content-Security-Policy sem scripts embutidos, `X-Frame-Options: DENY`, `nosniff`, `Referrer-Policy` e, fora do ambiente de desenvolvimento, HTTPS obrigatório com HSTS.
- **Banco:** a regra de não sobrepor horários também é uma restrição no PostgreSQL, e as consultas usam parâmetros (Entity Framework).

**Limites conhecidos:** o cadastro por e-mail não confirma o endereço, e a resposta de e-mail já cadastrado permite saber se um e-mail tem conta (mitigado pelo limite de tentativas). O Swagger é público de propósito. Em produção, use um usuário próprio no PostgreSQL, sem poderes de administrador, e configure `ForwardedHeaders` se houver proxy na frente, para o limite por IP funcionar.

## Testes

```powershell
dotnet test
```

Os testes usam SQLite em memória e não precisam de PostgreSQL.
