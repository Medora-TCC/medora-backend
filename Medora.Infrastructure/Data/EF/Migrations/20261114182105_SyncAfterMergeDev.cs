using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Medora.Infrastructure.Data.EF.Migrations
{
    /// <inheritdoc />
    public partial class SyncAfterMergeDev : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // vazia de propósito: sincroniza o snapshot após o merge com o dev.
            // As tabelas e colunas já são criadas pelas migrations do dev.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            
        }
    }
}
