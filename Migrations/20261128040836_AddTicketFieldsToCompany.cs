using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _24dex_backend_comercial.Migrations
{
    /// <inheritdoc />
    public partial class AddTicketFieldsToCompany : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TicketLegalText",
                table: "Companies",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TicketSchedule",
                table: "Companies",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TicketThanksMessage",
                table: "Companies",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            // Inicializa las empresas existentes con los textos que hoy usa el worker de impresion
            // (LaundryPrintWorker appsettings.json, seccion TicketSettings). Solo donde siguen en NULL.
            // Va dentro de EXEC porque en el script idempotente todo queda en un solo lote y SQL Server
            // compilaria el UPDATE antes de que existan las columnas nuevas ("Invalid column name").
            migrationBuilder.Sql(@"
EXEC(N'
UPDATE [Companies]
SET [TicketSchedule] = N''Horario Atencion Lunes a Sabado 08:00AM - 08:30PM''
WHERE [TicketSchedule] IS NULL;

UPDATE [Companies]
SET [TicketLegalText] =
    N''Despues de 90 dias vence el plazo de entrega, si el cliente no retira sus prendas la lavanderia podra disponer de estas.''
    + CHAR(10)
    + N''Despues de 48 horas pasado el recojo de prendas no hay lugar a reclamos.''
WHERE [TicketLegalText] IS NULL;

UPDATE [Companies]
SET [TicketThanksMessage] = N''GRACIAS POR SU PREFERENCIA''
WHERE [TicketThanksMessage] IS NULL;
');
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TicketLegalText",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "TicketSchedule",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "TicketThanksMessage",
                table: "Companies");
        }
    }
}
