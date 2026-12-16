using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PayLink.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class CreatePayLinkDatabase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "billers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    category = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    adapter_type = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    base_url = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    is_active = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_billers", x => x.id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    full_name = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    phone = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    email = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    password_hash = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    role = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    verification_level = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    status = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    blocked_until = table.Column<DateTimeOffset>(type: "datetime", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "biller_services",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    biller_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    required_fields_json = table.Column<string>(type: "text", nullable: false),
                    min_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    max_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    fee_type = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    fee_value = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    min_fee = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    tier_threshold = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    tier_fee_above_threshold = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    is_active = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_biller_services", x => x.id);
                    table.ForeignKey(
                        name: "FK_biller_services_billers_biller_id",
                        column: x => x.biller_id,
                        principalTable: "billers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "settlement_files",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    biller_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    settlement_date = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    file_name = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    total_records = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    imported_at = table.Column<DateTimeOffset>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_settlement_files", x => x.id);
                    table.ForeignKey(
                        name: "FK_settlement_files_billers_biller_id",
                        column: x => x.biller_id,
                        principalTable: "billers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "audit_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    actor_id = table.Column<Guid>(type: "char(36)", nullable: true),
                    actor_type = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    action = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    entity_type = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    entity_id = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false),
                    reason = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    details_json = table.Column<string>(type: "text", nullable: true),
                    occurred_at = table.Column<DateTimeOffset>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_audit_logs_users_actor_id",
                        column: x => x.actor_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "promotions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    biller_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    name = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    start_date = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    end_date = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    is_active = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    created_by = table.Column<Guid>(type: "char(36)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_promotions", x => x.id);
                    table.ForeignKey(
                        name: "FK_promotions_billers_biller_id",
                        column: x => x.biller_id,
                        principalTable: "billers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_promotions_users_created_by",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "system_configs",
                columns: table => new
                {
                    config_key = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    config_value = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    value_type = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    description = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    updated_by = table.Column<Guid>(type: "char(36)", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_system_configs", x => x.config_key);
                    table.ForeignKey(
                        name: "FK_system_configs_users_updated_by",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "wallets",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    user_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    currency = table.Column<string>(type: "varchar(3)", maxLength: 3, nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wallets", x => x.id);
                    table.ForeignKey(
                        name: "FK_wallets_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "payments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    reference = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    idempotency_key = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false),
                    customer_wallet_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    agent_id = table.Column<Guid>(type: "char(36)", nullable: true),
                    biller_service_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    account_identifier = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false),
                    bill_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    service_fee = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    total_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    agent_commission = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    state = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    failure_reason = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    biller_tx_ref = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: true),
                    retry_count = table.Column<int>(type: "int", nullable: false),
                    next_retry_at = table.Column<DateTimeOffset>(type: "datetime", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payments", x => x.id);
                    table.ForeignKey(
                        name: "FK_payments_biller_services_biller_service_id",
                        column: x => x.biller_service_id,
                        principalTable: "biller_services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payments_users_agent_id",
                        column: x => x.agent_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payments_wallets_customer_wallet_id",
                        column: x => x.customer_wallet_id,
                        principalTable: "wallets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "wallet_topups",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    wallet_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    agent_id = table.Column<Guid>(type: "char(36)", nullable: true),
                    method = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    external_ref = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false),
                    status = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wallet_topups", x => x.id);
                    table.ForeignKey(
                        name: "FK_wallet_topups_users_agent_id",
                        column: x => x.agent_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_wallet_topups_wallets_wallet_id",
                        column: x => x.wallet_id,
                        principalTable: "wallets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "biller_callbacks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    payment_id = table.Column<Guid>(type: "char(36)", nullable: true),
                    biller_code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    external_tx_ref = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false),
                    idempotency_token = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false),
                    payload_json = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    received_at = table.Column<DateTimeOffset>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_biller_callbacks", x => x.id);
                    table.ForeignKey(
                        name: "FK_biller_callbacks_payments_payment_id",
                        column: x => x.payment_id,
                        principalTable: "payments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ledger_entries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    wallet_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    payment_id = table.Column<Guid>(type: "char(36)", nullable: true),
                    entry_type = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    balance_bucket = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    reference = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false),
                    description = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ledger_entries", x => x.id);
                    table.ForeignKey(
                        name: "FK_ledger_entries_payments_payment_id",
                        column: x => x.payment_id,
                        principalTable: "payments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ledger_entries_wallets_wallet_id",
                        column: x => x.wallet_id,
                        principalTable: "wallets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "notifications",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    payment_id = table.Column<Guid>(type: "char(36)", nullable: true),
                    user_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    channel = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    template_code = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    recipient = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    body = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    retry_count = table.Column<int>(type: "int", nullable: false),
                    last_error = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    sent_at = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notifications", x => x.id);
                    table.ForeignKey(
                        name: "FK_notifications_payments_payment_id",
                        column: x => x.payment_id,
                        principalTable: "payments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_notifications_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "payment_state_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    payment_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    from_state = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: true),
                    to_state = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    event_name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    reason = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payment_state_history", x => x.id);
                    table.ForeignKey(
                        name: "FK_payment_state_history_payments_payment_id",
                        column: x => x.payment_id,
                        principalTable: "payments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "reconciliation_discrepancies",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    settlement_file_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    payment_id = table.Column<Guid>(type: "char(36)", nullable: true),
                    biller_tx_ref = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false),
                    discrepancy_type = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    paylink_state = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    biller_status = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    resolution_status = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    resolved_by = table.Column<Guid>(type: "char(36)", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reconciliation_discrepancies", x => x.id);
                    table.ForeignKey(
                        name: "FK_reconciliation_discrepancies_payments_payment_id",
                        column: x => x.payment_id,
                        principalTable: "payments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_reconciliation_discrepancies_settlement_files_settlement_fil~",
                        column: x => x.settlement_file_id,
                        principalTable: "settlement_files",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_reconciliation_discrepancies_users_resolved_by",
                        column: x => x.resolved_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "refund_requests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    payment_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    requested_by = table.Column<Guid>(type: "char(36)", nullable: false),
                    approved_by = table.Column<Guid>(type: "char(36)", nullable: true),
                    reason = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    status = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    decided_at = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_refund_requests", x => x.id);
                    table.ForeignKey(
                        name: "FK_refund_requests_payments_payment_id",
                        column: x => x.payment_id,
                        principalTable: "payments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_refund_requests_users_approved_by",
                        column: x => x.approved_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_refund_requests_users_requested_by",
                        column: x => x.requested_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "wallet_holds",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    wallet_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    payment_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    status = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wallet_holds", x => x.id);
                    table.ForeignKey(
                        name: "FK_wallet_holds_payments_payment_id",
                        column: x => x.payment_id,
                        principalTable: "payments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_wallet_holds_wallets_wallet_id",
                        column: x => x.wallet_id,
                        principalTable: "wallets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_actor_id",
                table: "audit_logs",
                column: "actor_id");

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_entity_type_entity_id_occurred_at",
                table: "audit_logs",
                columns: new[] { "entity_type", "entity_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "IX_biller_callbacks_idempotency_token",
                table: "biller_callbacks",
                column: "idempotency_token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_biller_callbacks_payment_id",
                table: "biller_callbacks",
                column: "payment_id");

            migrationBuilder.CreateIndex(
                name: "IX_biller_services_biller_id_code",
                table: "biller_services",
                columns: new[] { "biller_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_billers_code",
                table: "billers",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ledger_entries_payment_id",
                table: "ledger_entries",
                column: "payment_id");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_entries_wallet_id_created_at",
                table: "ledger_entries",
                columns: new[] { "wallet_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_notifications_payment_id",
                table: "notifications",
                column: "payment_id");

            migrationBuilder.CreateIndex(
                name: "IX_notifications_user_id",
                table: "notifications",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_state_history_payment_id_occurred_at",
                table: "payment_state_history",
                columns: new[] { "payment_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "IX_payments_agent_id",
                table: "payments",
                column: "agent_id");

            migrationBuilder.CreateIndex(
                name: "IX_payments_biller_service_id",
                table: "payments",
                column: "biller_service_id");

            migrationBuilder.CreateIndex(
                name: "IX_payments_customer_wallet_id",
                table: "payments",
                column: "customer_wallet_id");

            migrationBuilder.CreateIndex(
                name: "IX_payments_idempotency_key",
                table: "payments",
                column: "idempotency_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payments_reference",
                table: "payments",
                column: "reference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_promotions_biller_id",
                table: "promotions",
                column: "biller_id");

            migrationBuilder.CreateIndex(
                name: "IX_promotions_created_by",
                table: "promotions",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_reconciliation_discrepancies_payment_id",
                table: "reconciliation_discrepancies",
                column: "payment_id");

            migrationBuilder.CreateIndex(
                name: "IX_reconciliation_discrepancies_resolved_by",
                table: "reconciliation_discrepancies",
                column: "resolved_by");

            migrationBuilder.CreateIndex(
                name: "IX_reconciliation_discrepancies_settlement_file_id",
                table: "reconciliation_discrepancies",
                column: "settlement_file_id");

            migrationBuilder.CreateIndex(
                name: "IX_refund_requests_approved_by",
                table: "refund_requests",
                column: "approved_by");

            migrationBuilder.CreateIndex(
                name: "IX_refund_requests_payment_id",
                table: "refund_requests",
                column: "payment_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_refund_requests_requested_by",
                table: "refund_requests",
                column: "requested_by");

            migrationBuilder.CreateIndex(
                name: "IX_settlement_files_biller_id",
                table: "settlement_files",
                column: "biller_id");

            migrationBuilder.CreateIndex(
                name: "IX_system_configs_updated_by",
                table: "system_configs",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "IX_users_email",
                table: "users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_phone",
                table: "users",
                column: "phone",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wallet_holds_payment_id",
                table: "wallet_holds",
                column: "payment_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wallet_holds_wallet_id",
                table: "wallet_holds",
                column: "wallet_id");

            migrationBuilder.CreateIndex(
                name: "IX_wallet_topups_agent_id",
                table: "wallet_topups",
                column: "agent_id");

            migrationBuilder.CreateIndex(
                name: "IX_wallet_topups_wallet_id",
                table: "wallet_topups",
                column: "wallet_id");

            migrationBuilder.CreateIndex(
                name: "IX_wallets_user_id",
                table: "wallets",
                column: "user_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "audit_logs");

            migrationBuilder.DropTable(
                name: "biller_callbacks");

            migrationBuilder.DropTable(
                name: "ledger_entries");

            migrationBuilder.DropTable(
                name: "notifications");

            migrationBuilder.DropTable(
                name: "payment_state_history");

            migrationBuilder.DropTable(
                name: "promotions");

            migrationBuilder.DropTable(
                name: "reconciliation_discrepancies");

            migrationBuilder.DropTable(
                name: "refund_requests");

            migrationBuilder.DropTable(
                name: "system_configs");

            migrationBuilder.DropTable(
                name: "wallet_holds");

            migrationBuilder.DropTable(
                name: "wallet_topups");

            migrationBuilder.DropTable(
                name: "settlement_files");

            migrationBuilder.DropTable(
                name: "payments");

            migrationBuilder.DropTable(
                name: "biller_services");

            migrationBuilder.DropTable(
                name: "wallets");

            migrationBuilder.DropTable(
                name: "billers");

            migrationBuilder.DropTable(
                name: "users");
        }
    }
}
