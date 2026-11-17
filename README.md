# Backend Medora

<!-- TODO: Colocar descrição e informações importantes-->

# Update do banco
Usar comando
```bash
dotnet ef database update --project Medora.Infrastructure --startup-project Medora.Api --connection "Host=localhost;Port=10007;Database=medora;Username=admin;Password=admin_pwd"
```
# Documenso (assinatura digital)
O Documenso sobe com o banco vazio e o cadastro desligado. Depois do `up` do compose, rodar uma vez:
```bash
tools/documenso/criar-conta-dev.sh
```
O script cria a conta `assinatura@medora.local` (senha `medora_dev`) e o token de API que já está nos `appsettings`. Sem isso, o Worker recebe 401 do Documenso.

# Testes
Os testes sobem Postgres, Redis e RabbitMQ próprios pelo Testcontainers; o banco de desenvolvimento não é usado.

Com Docker, basta:
```bash
dotnet test Medora.Api.Tests
```

Com Podman, o Testcontainers precisa do socket:
```bash
systemctl --user enable --now podman.socket
DOCKER_HOST=unix:///run/user/$(id -u)/podman/podman.sock TESTCONTAINERS_RYUK_DISABLED=true dotnet test Medora.Api.Tests
```
