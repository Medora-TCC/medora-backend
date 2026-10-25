# Backend Medora

<!-- TODO: Colocar descrição e informações importantes-->

# Update do banco
Usar comando
```bash
dotnet ef database update --project Medora.Infrastructure --startup-project Medora.Api --connection "Host=localhost;Port=10007;Database=medora;Username=admin;Password=admin_pwd"
```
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
