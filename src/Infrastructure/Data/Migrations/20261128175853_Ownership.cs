using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Ownership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OwnerId",
                schema: "public",
                table: "Transactions",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "OwnerId",
                schema: "public",
                table: "Categories",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OwnerId",
                schema: "public",
                table: "BudgetItems",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "OwnerId",
                schema: "public",
                table: "Accounts",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000001"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000002"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000003"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000004"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000005"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000006"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000007"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000008"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000009"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000010"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000011"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000012"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000013"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000014"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000015"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000016"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000017"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000018"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000019"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000020"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000021"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000022"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000023"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000024"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000025"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000026"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000027"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000028"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000029"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000030"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000031"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000032"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000033"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000034"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000035"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000036"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000037"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000038"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000039"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000040"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000041"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000042"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000043"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000044"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000045"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000046"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000047"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000048"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000049"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000050"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000051"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000052"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000053"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000054"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000055"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000056"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000057"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000058"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000059"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000060"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000061"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000062"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000063"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000064"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000065"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000066"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000067"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000068"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000069"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000070"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000071"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000072"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000073"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000074"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000075"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000076"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000077"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000078"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000079"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000080"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000081"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000082"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000083"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000084"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000085"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000086"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000087"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000088"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000089"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000090"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000091"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000092"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000093"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000094"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000095"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000096"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000097"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000098"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000099"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000100"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000101"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000102"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000103"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000104"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000105"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000106"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000107"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000108"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000109"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000110"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000111"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000112"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000113"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000114"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000115"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000116"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000117"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000118"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000119"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000120"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000121"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000122"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000123"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000124"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000125"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000126"),
                column: "OwnerId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "Categories",
                keyColumn: "CategoryId",
                keyValue: new Guid("70666376-3200-0000-0000-000000000127"),
                column: "OwnerId",
                value: null);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_OwnerId",
                schema: "public",
                table: "Transactions",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_OwnerId",
                schema: "public",
                table: "Categories",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_BudgetItems_OwnerId",
                schema: "public",
                table: "BudgetItems",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_OwnerId",
                schema: "public",
                table: "Accounts",
                column: "OwnerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Transactions_OwnerId",
                schema: "public",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_Categories_OwnerId",
                schema: "public",
                table: "Categories");

            migrationBuilder.DropIndex(
                name: "IX_BudgetItems_OwnerId",
                schema: "public",
                table: "BudgetItems");

            migrationBuilder.DropIndex(
                name: "IX_Accounts_OwnerId",
                schema: "public",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                schema: "public",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                schema: "public",
                table: "Categories");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                schema: "public",
                table: "BudgetItems");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                schema: "public",
                table: "Accounts");
        }
    }
}
