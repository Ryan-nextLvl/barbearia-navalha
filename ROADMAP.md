# ROADMAP — Barbearia App (demonstração)

> Sistema de agendamento e fila para barbearias, feito em **C# / .NET**.
> Nome fictício da demo: **Navalha & Cia**. Nome, preços, serviços e identidade visual são substituíveis por configuração, para adaptar a um cliente real no futuro.

---

## 1. Objetivo

- **Portfólio:** mostrar domínio de ASP.NET Core, Entity Framework, SignalR, autenticação, testes e deploy.
- **Produto:** servir de base para vender a uma barbearia real, trocando só a marca e os dados.

## 2. Escopo (MVP)

### Cliente
- Cadastro e login.
- Vitrine de serviços (foto, preço, duração), por categoria: cortes, barba, combos.
- Agendamento: escolher serviço → barbeiro (ou "qualquer") → dia → horário livre.
- Fila ao vivo: posição, tempo estimado e avisos ("você é quase o próximo").
- Cancelamento pelo próprio cliente.
- Notificação push no navegador quando estiver perto da vez.

### Administrador
- Painel do dia: agendados, na fila, cancelados, faturamento.
- Lista de agendamentos com status.
- Botão "Chamar próximo".
- CRUD de serviços (vitrine), barbeiros e horários de trabalho.
- Histórico de cancelamentos e faltas.

### Fora do MVP (futuro)
- Notificação por WhatsApp (API oficial da Meta).
- Pagamento online (Pix).
- Multi-barbearia (vender para várias com o mesmo sistema).
- Programa de fidelidade.

## 3. Stack

| Camada | Tecnologia | Por quê |
|---|---|---|
| Backend | ASP.NET Core 8 (Web API) | Padrão de mercado em C# |
| Banco | PostgreSQL + Entity Framework Core | ORM com migrations e LINQ |
| Tempo real | SignalR | Atualiza a fila sem recarregar a página |
| Autenticação | ASP.NET Identity + JWT | Login com papéis (Cliente / Admin) |
| Frontend | Blazor WebAssembly (ou React) | Blazor mantém tudo em C# |
| Push | Web Push (VAPID) + Service Worker | Notificação gratuita e oficial |
| Testes | xUnit + FluentAssertions | Testar as regras de negócio |
| Documentação da API | Swagger | Recrutador testa a API no navegador |
| Deploy | Docker + Render (ou Azure) | Projeto no ar com link público |
| CI | GitHub Actions | Build e testes automáticos a cada push |

## 4. Arquitetura (camadas)

```
BarbeariaApp/
├── src/
│   ├── BarbeariaApp.Api/             # Controllers, Hubs (SignalR), Program.cs
│   ├── BarbeariaApp.Application/     # Services (regras/processos), DTOs, validações
│   ├── BarbeariaApp.Domain/          # Entidades, enums, regras puras
│   ├── BarbeariaApp.Infrastructure/  # DbContext, migrations, repositórios, push
│   └── BarbeariaApp.Web/             # Frontend (Blazor)
├── tests/
│   └── BarbeariaApp.Tests/
├── docker-compose.yml
├── README.md
└── ROADMAP.md
```

Regra de ouro: **Domain não depende de ninguém**; Api → Application → Domain; Infrastructure implementa as interfaces da Application.

## 5. Modelo de dados

**Cliente**: Id, Nome, Telefone, Email, SenhaHash, CriadoEm
**Barbeiro**: Id, Nome, FotoUrl, Ativo
**HorarioTrabalho**: Id, BarbeiroId, DiaSemana, Inicio, Fim
**Servico**: Id, Nome, Categoria, Preco, DuracaoMinutos, FotoUrl, Ativo
**Agendamento**: Id, ClienteId, BarbeiroId, ServicoId, DataHora, Tipo (Agendado | Encaixe), Status, PosicaoFila, CriadoEm, CanceladoEm, MotivoCancelamento
**PushSubscription**: Id, ClienteId, Endpoint, P256dh, Auth
**ConfiguracaoBarbearia**: Nome, LogoUrl, CorPrincipal, ToleranciaAtrasoMin, AntecedenciaCancelamentoMin

`StatusAgendamento`: Agendado → NaFila → EmAtendimento → Concluido | Cancelado | Falta

## 6. Regras de negócio

1. **Sem conflito de horário:** um barbeiro não pode ter dois agendamentos que se sobreponham (início + duração do serviço).
2. **Só dentro do expediente:** o horário precisa caber no HorarioTrabalho do barbeiro.
3. **Fila híbrida:** quem agendou tem prioridade no seu horário; quem chega sem marcar (encaixe) entra nas brechas.
4. **Tolerância de atraso:** passou de X minutos (padrão 10) → vai para o fim da fila ou vira Falta.
5. **Tempo estimado:** soma das durações dos serviços à frente.
6. **Chamada:** faltando 2 pessoas → aviso "prepare-se"; na vez → "é sua vez".
7. **Cancelamento:** permitido até X minutos antes; libera o horário e todos atrás sobem uma posição.
8. **Fila por barbeiro** (cada barbeiro tem a sua; "qualquer" entra na mais curta).

## 7. Endpoints principais

```
POST   /api/auth/registrar
POST   /api/auth/login
GET    /api/servicos
GET    /api/barbeiros
GET    /api/horarios-livres?barbeiroId=&servicoId=&data=
POST   /api/agendamentos
DELETE /api/agendamentos/{id}          (cancelar)
GET    /api/agendamentos/meus
GET    /api/fila/{barbeiroId}
POST   /api/admin/fila/{barbeiroId}/chamar-proximo   [Admin]
GET    /api/admin/painel?data=                       [Admin]
CRUD   /api/admin/servicos | /api/admin/barbeiros    [Admin]
POST   /api/push/inscrever
HUB    /hubs/fila   (eventos: FilaAtualizada, SuaVezChegando, SuaVez)
```

## 8. Fases de desenvolvimento

- [ ] **Fase 0 — Setup:** solução, projetos, Docker com PostgreSQL, Swagger, GitHub Actions.
- [ ] **Fase 1 — Domínio e banco:** entidades, DbContext, migrations, dados de exemplo (seed).
- [ ] **Fase 2 — Vitrine:** CRUD de serviços e barbeiros.
- [ ] **Fase 3 — Agendamento:** horários livres + regras 1 e 2, com testes.
- [ ] **Fase 4 — Autenticação:** Identity + JWT, papéis Cliente/Admin.
- [ ] **Fase 5 — Cancelamento:** regra 7, com testes.
- [ ] **Fase 6 — Fila em tempo real:** SignalR + regras 3 a 6.
- [ ] **Fase 7 — Painel admin.**
- [ ] **Fase 8 — Frontend:** telas do protótipo (vitrine, horários, fila, painel).
- [ ] **Fase 9 — Push:** Service Worker + Web Push.
- [ ] **Fase 10 — Deploy e README:** no ar, GIF, seção "Tecnologias e por quê".

## 9. Personalização para cliente real

Tudo que muda de uma barbearia para outra fica em `ConfiguracaoBarbearia` e no seed: nome, logo, cor principal, serviços, preços, barbeiros, horários, tolerância. Nenhuma marca fica fixa no código.

## 10. Critérios de pronto (MVP)

- Cliente agenda, acompanha a fila e cancela pelo celular.
- Admin vê o dia e chama o próximo, e a tela do cliente atualiza sozinha.
- Regras 1, 2, 4 e 7 cobertas por testes passando no CI.
- Projeto no ar com Swagger público e README com GIF.

## 11. Convenções

- Commits: `feat:`, `fix:`, `test:`, `docs:`, `refactor:`.
- Uma branch por fase (`fase-3-agendamento`), merge na `main` com testes passando.
- Código e nomes de domínio em português (Agendamento, Servico); termos técnicos em inglês (Controller, Service).
