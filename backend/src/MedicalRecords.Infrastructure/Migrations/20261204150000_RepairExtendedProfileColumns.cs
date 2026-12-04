using MedicalRecords.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MedicalRecords.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261204150000_RepairExtendedProfileColumns")]
public sealed class RepairExtendedProfileColumns : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE "PatientProfiles"
                ADD COLUMN IF NOT EXISTS "FirstName" text NULL,
                ADD COLUMN IF NOT EXISTS "LastName" text NULL,
                ADD COLUMN IF NOT EXISTS "DateOfBirth" timestamp with time zone NULL;

            ALTER TABLE "DoctorProfiles"
                ADD COLUMN IF NOT EXISTS "FirstName" text NULL,
                ADD COLUMN IF NOT EXISTS "LastName" text NULL,
                ADD COLUMN IF NOT EXISTS "DateOfBirth" timestamp with time zone NULL;

            ALTER TABLE "PharmacyProfiles"
                ADD COLUMN IF NOT EXISTS "FirstName" text NULL,
                ADD COLUMN IF NOT EXISTS "LastName" text NULL,
                ADD COLUMN IF NOT EXISTS "DateOfBirth" timestamp with time zone NULL;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Keep columns that may have belonged to the schema before this migration.
    }
}
