# 06 — Wallet Security Report

- **Implementation:** `src/Mirror.Security/AesGcmEncryptor.cs`, `src/Mirror.Security/WalletService.cs`
- **Cryptography:** AES-256-GCM, PBKDF2-HMAC-SHA256 (`100,000` iterations), 32-byte random salt, 12-byte random nonce, 16-byte authentication tag, magic header `MIRW`.
- **Verification:** `ExportServiceTests` verify password-protected `.mirrorwallet` export, restore, and wrong-password rejection.
- **Remaining Limitations:** `ImportWalletAsync` restores core tables (`sessions`, `patterns`, `flow_sessions`, `baselines`) without a wrapping transaction across all 15 tables; PBKDF2 100k iterations is retained for compatibility with existing wallets (600k recommended in future `MIRW2` format).
