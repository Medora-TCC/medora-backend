using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medora.Infrastructure.Data.EF.Migrations
{
    /// <summary>
    /// Migration deliberadamente vazia. O token de concorrência de
    /// <c>DocumentSignatures</c> é o <c>xmin</c>, coluna de SISTEMA do Postgres (o id da
    /// transação que escreveu a linha): ela já existe em toda tabela e não pode ser criada
    /// — <c>ADD COLUMN "xmin"</c> falha com "column name xmin conflicts with a system
    /// column name". O que o EF Core precisa é apenas saber que a propriedade existe, e
    /// isso vem do snapshot do modelo, que esta migration mantém em dia. Sem ela, todo
    /// <c>migrations add</c> seguinte voltaria a gerar o AddColumn que não pode rodar.
    /// </summary>
    public partial class AddDocumentSignatureConcurrencyToken : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
