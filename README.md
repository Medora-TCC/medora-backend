# Backend Medora

<!-- TODO: Colocar descrição e informações importantes-->

# Update do banco
Usar comando
```bash
dotnet ef database update --project Medora.Infrastructure --startup-project Medora.Api --connection "Host=localhost;Port=10007;Database=medora;Username=admin;Password=admin_pwd"
```