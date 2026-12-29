// /*
//  * Copyright (c) 2025 Nico Philipp * Datei: SchuldenbuchContext.cs
//  */
using Microsoft.EntityFrameworkCore;
using Schuldenbuch.Core.Entities;

namespace Server.Database
{
    public class SchuldenbuchContext : DbContext
    {
        public SchuldenbuchContext(DbContextOptions<SchuldenbuchContext> options) : base(options)
        {    
        }


        public DbSet<PersonEntity> Persons { get; set; }
        public DbSet<DebtEntity> Debts { get; set; }
        public DbSet<UserEntity> Users { get; set; }
        public DbSet<FinanceEntryEntity> FinanceEntries { get; set; }
        public DbSet<RefreshTokenEntity> RefreshTokens { get; set; }
        public DbSet<ExpenseEntity> Expenses => Set<ExpenseEntity>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // 1. Set the default schema for this Context to "schuldenbuch"
            modelBuilder.HasDefaultSchema("schuldenbuch");

            // 2. Configure the table names for each entity
            modelBuilder.Entity<PersonEntity>()
                .ToTable("Persons", "public"); // Explicitly set the table name and schema for PersonEntity

            modelBuilder.Entity<DebtEntity>()
                .ToTable("Debts", "public"); // Explicitly set the table name and schema for DebtEntity

            modelBuilder.Entity<UserEntity>()
                .ToTable("Users", "public"); // Explicitly set the table name and schema for UserEntity

            modelBuilder.Entity<FinanceEntryEntity>()
                .ToTable("FinanceEntries", "public");

            // Geldbeträge mit fester Genauigkeit (2 Nachkommastellen)
            modelBuilder.Entity<FinanceEntryEntity>()
                .Property(f => f.Rate)
                .HasPrecision(18, 2);

            modelBuilder.Entity<FinanceEntryEntity>()
                .Property(f => f.TotalAmount)
                .HasPrecision(18, 2);

            // Zahltag muss zwischen 1 und 31 liegen
            modelBuilder.Entity<FinanceEntryEntity>()
                .ToTable(t => t.HasCheckConstraint("CK_FinanceEntries_PaymentDay", "\"PaymentDay\" BETWEEN 1 AND 31"));

modelBuilder.Entity<ExpenseEntity>()
    .ToTable("Expenses", "public");

// Geldbetrag mit 2 Nachkommastellen, wie bei den Finanzen
modelBuilder.Entity<ExpenseEntity>()
    .Property(e => e.Amount)
    .HasPrecision(18, 2);

// Beziehung zum Benutzer, beim Löschen des Kontos werden die Einträge mitgelöscht
modelBuilder.Entity<ExpenseEntity>()
    .HasOne(e => e.User)
    .WithMany()
    .HasForeignKey(e => e.UserId)
    .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RefreshTokenEntity>()
    .ToTable("RefreshTokens", "public");

            modelBuilder.Entity<RefreshTokenEntity>()
                .HasIndex(r => r.TokenHash)
                .IsUnique();

            modelBuilder.Entity<RefreshTokenEntity>()
                .HasOne<UserEntity>()
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // 3. Configure the relationships between entities
            // Configure the relationship between PersonEntity and UserEntity
            modelBuilder.Entity<PersonEntity>()
                .HasOne(p => p.User)
                .WithMany(u => u.Persons)
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade); // Optional: Specify delete behavior

            // E-Mail eindeutig. Mehrere NULL-Werte sind in PostgreSQL erlaubt, Bestandsnutzer ohne Adresse bleiben möglich.
            modelBuilder.Entity<UserEntity>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // Configure the relationship between FinanceEntryEntity and UserEntity
            modelBuilder.Entity<FinanceEntryEntity>()
                .HasOne(f => f.User)
                .WithMany()
                .HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure the relationship between DebtEntity and PersonEntity
            modelBuilder.Entity<DebtEntity>()
                .HasOne(d => d.Person)
                .WithMany(p => p.Debts)
                .HasForeignKey(d => d.PersonId)
                .OnDelete(DeleteBehavior.Cascade); // Optional: Specify delete behavior

        }
    }
}