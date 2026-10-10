# Pagamentos com Mercado Pago (sandbox) — guia de teste

Guia para rodar e testar o pagamento de teleconsultas no backend. Tudo aqui usa **contas e cartões de teste**: nenhum dinheiro real é movimentado.

## 1. Como o fluxo funciona

```
Paciente agenda (Scheduled) ──paga──▶ reserva no cartão (AwaitingConfirmation)
                                         │
                       médico confirma ──┴── médico recusa
                       captura o valor        cancela a reserva
                       (Confirmed)            (Canceled, sem cobrança)
```

- O **cartão nunca passa pelo backend**: o app troca os dados por um token direto com o Mercado Pago e a API recebe só `token`, `paymentMethodId` (bandeira) e `installments`.
- O **valor e o e-mail do pagador vêm do servidor**: o preço é congelado na consulta (`Appointments.Price`) a partir de `Doctors.TeleconsultationPrice`; se o médico não tem preço, vale `Payment:DefaultTeleconsultationPrice`.
- A reserva vale **5 dias**. O valor só é cobrado (capturado) quando o médico confirma.
- O paciente que cancela uma consulta paga: se só havia a reserva, ela é liberada; se já foi capturado, o valor é **estornado**.

| Endpoint | Quem | O que faz |
|---|---|---|
| `POST /api/appointments/{id}/payment` | paciente | reserva o valor. Corpo: `{ "token", "paymentMethodId", "installments" }` |
| `POST /api/appointments/{id}/confirm` | médico | confirma e captura |
| `POST /api/appointments/{id}/reject` | médico | recusa e cancela a reserva |
| `PATCH /api/appointments/{id}/status` com `{"status":"Canceled"}` | paciente ou médico | cancela; libera a reserva ou estorna |

Códigos de resposta do pagamento: `204` ok, `400` dados inválidos, `404` consulta não é do paciente, `409` consulta não está aguardando pagamento, `422` cartão recusado.

## 2. Escolher o gateway

| `PaymentGateway:Type` | Comportamento |
|---|---|
| ausente ou `Fake` | gateway em memória, sem rede. Token com `fail` recusa; com `pending` fica pendente. Ótimo para desenvolver sem conta no Mercado Pago |
| `MercadoPago` | sandbox real, via API de **Orders** |

Para o Fake, `PaymentGateway:Scenario` aceita `success`, `failure` ou `pending`.

## 3. Configurar o Mercado Pago (uma vez)

### 3.1 Contas de teste

1. Entre em [Mercado Pago Developers](https://www.mercadopago.com.br/developers/panel/app), crie uma aplicação (**Checkout Transparente**) e abra **Contas de teste**.
2. Crie duas: uma **Vendedor** e uma **Comprador**. O painel mostra usuário, senha e código de verificação de cada uma.
3. Abra uma janela anônima, **entre na conta vendedora de teste** e crie lá uma aplicação (Checkout Transparente).

### 3.2 Credenciais (a parte que mais confunde)

> A API de Orders recusa credenciais `TEST-...` com: *"Test credentials are not supported, use test users with production credentials to sandbox environment"*. Para o sandbox, use as credenciais **de produção da conta vendedora de teste** (`APP_USR-...`). Como a conta é fictícia, nada é cobrado de verdade. **Nunca use as credenciais de produção da sua conta pessoal.**

Na aplicação da conta vendedora de teste, copie as duas:

| Credencial | Formato | Para onde vai |
|---|---|---|
| **Public Key** | `APP_USR-` + UUID (blocos curtos) | no **app**, em `EXPO_PUBLIC_MP_PUBLIC_KEY` (ver o guia do app) |
| **Access Token** | `APP_USR-<n° da aplicação>-<data>-<código>-<id do usuário>` | nos **User Secrets do backend** (abaixo) |

Os dois precisam ser da **mesma aplicação**. Se trocar um pelo outro, o Mercado Pago responde `403 At least one policy returned UNAUTHORIZED`.

### 3.3 Segredos do backend (User Secrets)

O Access Token **nunca** vai para o repositório. Na raiz do repositório:

```bash
dotnet user-secrets set "PaymentGateway:Type" "MercadoPago" --project Medora.Api
dotnet user-secrets set "PaymentGateway:MercadoPago:AccessToken" "APP_USR-cole-o-access-token-aqui" --project Medora.Api
dotnet user-secrets set "PaymentGateway:MercadoPago:PayerEmailOverride" "test@testuser.com" --project Medora.Api
```

- `PayerEmailOverride` (**só desenvolvimento**) troca o e-mail do pagador por um e-mail de teste, porque o sandbox não aceita e-mails de usuários reais. Em produção, não defina.
- Para conferir sem expor o valor: `dotnet user-secrets list --project Medora.Api` e olhe apenas o começo (`APP_USR-`) e o final (id do usuário) do token. Não cole essa saída em chats.
- Se a API subir com `Type = MercadoPago` e sem Access Token, ela **se recusa a iniciar** de propósito.
- Reinicie a API depois de mudar secrets.

Outras chaves (opcionais): `PaymentGateway:MercadoPago:BaseUrl`, `PaymentGateway:MercadoPago:TimeoutSeconds` (padrão 10) e `Payment:DefaultTeleconsultationPrice` (150 em `appsettings.Development.json`).

## 4. Cartões de teste

Vale só em conta de teste. **O resultado é decidido pelo nome do titular**, não pelo número.

| Bandeira | Número | CVV | Validade |
|---|---|---|---|
| Visa | `4235 6477 2802 5682` | 123 | 11/30 |
| Mastercard | `5480 8328 0103 3311` | 123 | 11/30 |
| American Express | `3753 651535 56885` | 1234 | 11/30 |
| Elo (débito) | `5067 7667 8388 8311` | 123 | 11/30 |

CPF do titular para os testes: `123.456.789-09`.

> **O que já foi testado de ponta a ponta:** o **Visa** (`APRO` e `OTHE`). Mastercard e Amex usam o mesmo caminho, mas não foram exercitados. O Elo de teste do Mercado Pago é de **débito**, e o fluxo paga como **crédito**, então pode ser recusado: prefira Visa ou Mastercard.

| Nome do titular | Resultado |
|---|---|
| `APRO` | aprovado |
| `OTHE` | recusa geral |
| `FUND` | saldo insuficiente |
| `SECU` | código de segurança inválido |
| `EXPI` | problema na validade |
| `CONT` | pagamento pendente |

## 5. Subir o ambiente local

1. Docker com Postgres, RabbitMQ e Mailpit. O Mailpit não sobe sozinho: `docker compose -f compose/docker-compose.yaml up -d --no-deps mailtpit` (o nome do serviço tem esse erro de digitação no compose). A caixa de e-mails fica em <http://localhost:10009>.
2. **Worker** rodando (`dotnet run --project Medora.Worker`): é ele que envia os e-mails, inclusive o **código de login (MFA)**, que você lê no Mailpit.
3. API rodando. **Dica para o Visual Studio:** com o depurador, cada exceção tratada (`ConflictException`, `PaymentFailedException`, `MfaRequiredException`...) pausa o programa e as chamadas ficam penduradas. Rode com **Ctrl+F5** (sem depurador) ou desmarque *Break when thrown* para essas exceções.
4. Migrations aplicadas (`AddPaymentPricing` cria `Appointments.Price`, `Doctors.TeleconsultationPrice` e `Payments.Installments`).

### Dados de exemplo (seed)

Com a API **parada** (ela trava as DLLs), na raiz do repositório:

```powershell
.\Medora.Api.Tests\Seeding\seed-master.ps1
```

O seed **acrescenta** médicos com preço e consultas online com pagamentos em todos os estados. Os ids de gateway dessas linhas são fictícios (`seed_...`): confirmar, recusar ou estornar essas consultas contra o Mercado Pago real vai falhar, porque o pedido não existe lá. Elas servem para telas e listas. Para um teste real, agende uma consulta nova.

Os usuários do seed usam uma senha padrão de teste, definida em `Medora.Api.Tests/Fakers/UserFaker.cs` (`DefaultTestPassword`).

## 6. Roteiro de teste

Pelo app (ver o guia do app) ou pela API. Pela API, em ordem:

1. **Login do paciente:** `POST /api/auth/login`. Resposta `403 mfa_required`.
2. `POST /api/mfa` com `{"action":"Login"}` e o `mfa_token` como Bearer. O código chega no Mailpit.
3. `POST /api/mfa/auth/verify` com `{"code":"...","rememberDevice":false}`. Devolve o `accessToken`.
4. **Agendar:** `GET /api/doctors/availability/{doctorId}/range?From=...&To=...&Type=Online` para ver horários e `POST /api/appointments` com `{doctorId, date, slotTime, type:"Online"}`. Anote o `appointmentId`; a consulta nasce `Scheduled` com o preço congelado.
5. **Pagar:** gere um token de cartão (seção 7) e `POST /api/appointments/{id}/payment`.
6. **Médico:** repita os passos 1 a 3 com um médico e chame `/confirm` ou `/reject`.

Resultados esperados:

| Cenário | Esperado |
|---|---|
| Pagar com `APRO` | `204`; consulta `AwaitingConfirmation`; pagamento `Authorized` |
| Médico confirma | `204`; `Confirmed` / `Captured` |
| Médico recusa | `204`; `Canceled` / `Cancelled` (sem cobrança) |
| Paciente cancela só reservada | `204`; `Canceled` / `Cancelled` |
| Paciente cancela já capturada | `204`; `Canceled` / `Refunded` (motivo `PatientCancellation`) |
| Pagar com `OTHE` | `422`; consulta continua `Scheduled`; nada gravado |
| Pagar de novo uma consulta paga | `409` |
| Confirmar consulta que não é do médico | `404` |
| Cancelar com menos de 24 h (paciente) ou 72 h (médico) | `409` |

## 7. Gerar um token de cartão pela linha de comando

O token vale para **um único pagamento** e expira em pouco tempo. Use a **Public Key** (PowerShell):

```powershell
$pk = Read-Host "Public Key (APP_USR-...)"
$body = '{"card_number":"4235647728025682","security_code":"123","expiration_month":11,"expiration_year":2030,"cardholder":{"name":"APRO","identification":{"type":"CPF","number":"12345678909"}}}'
(Invoke-RestMethod -Method Post -Uri "https://api.mercadopago.com/v1/card_tokens?public_key=$pk" -ContentType "application/json" -Body $body).id
```

## 8. Problemas comuns

| Sintoma | Causa | Solução |
|---|---|---|
| `401 Test credentials are not supported` | credencial `TEST-...` | use as credenciais `APP_USR-...` da conta vendedora de teste |
| `403 At least one policy returned UNAUTHORIZED` | Public Key colada no lugar do Access Token (ou chaves de aplicações diferentes) | confira o formato: Access Token tem 5 blocos e termina no id do usuário |
| `400 Invalid users involved` / `403 Payer email forbidden` / `500 internal_error` ao usar credenciais `TEST-` | o mesmo problema das credenciais `TEST-` | idem |
| `422` em toda tentativa | cartão recusado (titular `OTHE`?) ou token já usado | gere um token novo e use `APRO` |
| `409` ao pagar | consulta já paga, cancelada ou não é online | veja o status da consulta |
| Chamadas penduradas sem resposta | depurador do Visual Studio parado numa exceção tratada | Ctrl+F5 ou continue (F5) |
| Código do MFA não chega | Worker ou Mailpit desligado | suba os dois |
| A página de credenciais do painel dá "Ocorreu um erro" | instabilidade do painel do Mercado Pago | tente de novo mais tarde |

## 9. Segurança e LGPD

- Dados de cartão **não entram no backend nem nos logs**. Os logs de falha do gateway registram só método, caminho, status HTTP e a mensagem curta do erro, **sem o corpo da resposta**.
- Segredos só em User Secrets ou variáveis de ambiente; nunca no repositório. Se um token for exposto (chat, print), gere outro no painel.
- O `Payment` não tem exclusão lógica de propósito (registro financeiro).
- O repasse ao médico (split) **não existe**: a plataforma recebe o valor integral. Está fora do escopo atual.
