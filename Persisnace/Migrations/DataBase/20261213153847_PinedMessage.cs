using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persisnace.Migrations.DataBase
{
    /// <inheritdoc />
    public partial class PinedMessage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MessagePins",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MessageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PinnedByUserId = table.Column<long>(type: "bigint", nullable: false),
                    IsShared = table.Column<bool>(type: "bit", nullable: false),
                    PinnedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MessagePins", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MessagePins_Messages_MessageId",
                        column: x => x.MessageId,
                        principalTable: "Messages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MessagePins_ConversationId",
                table: "MessagePins",
                column: "ConversationId");

            migrationBuilder.CreateIndex(
                name: "IX_MessagePins_MessageId_PinnedByUserId_IsShared",
                table: "MessagePins",
                columns: new[] { "MessageId", "PinnedByUserId", "IsShared" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MessagePins");
        }
    }
}
