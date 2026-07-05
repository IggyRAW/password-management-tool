# Password Manager

C# WPF 製のデスクトップパスワードマネージャーです。MVVM アーキテクチャ、SQLite ストレージ、AES-256-GCM 暗号化、PBKDF2 鍵導出を採用しています。

## 機能

- マスターパスワードによる Vault 保護
- 初回セットアップ（Vault 作成）とログイン
- エントリの追加・編集・削除
- **プロジェクト**単位での整理（例: クライアントA、社内基盤）
- **タグ**による横断的な絞り込み（例: `aws`, `rds`, `production`）
- タイトル検索とカテゴリフィルタ
- 詳細パネルからユーザー名・パスワード・URL をコピー
- カテゴリ: AWS / Database / Server / API / Web Account
- Material Design ダークテーマ UI

## 必要条件

- [.NET 10 SDK](https://dotnet.microsoft.com/download)（または .NET 8+ と WPF 対応ランタイム）
- Windows

## セットアップ

```bash
git clone <repository-url>
cd password-management-tool
dotnet restore
dotnet build
```

## 実行

```bash
dotnet run --project PasswordManager
```

## テスト

```bash
dotnet test
```

## データ保存場所

Vault データベースは以下に保存されます:

```
%LocalAppData%\PasswordManager\vault.db
```

マスターパスワードを「記憶する」にチェックした場合、Windows DPAPI で暗号化したデータを JSON に保存します（平文では保存しません）:

```
%LocalAppData%\PasswordManager\remembered-master.json
```

このファイルは **現在の Windows ユーザーアカウントでのみ** 復号できます。次回起動時に自動ログインします。

## セキュリティ概要

| 項目 | 方式 |
|------|------|
| 鍵導出 | PBKDF2-HMAC-SHA256（600,000 反復） |
| 暗号化 | AES-256-GCM |
| Salt | 32 bytes ランダム |
| 平文保存 | タイトル・カテゴリ・日時のみ |
| 暗号化対象 | ユーザー名・パスワード・URL・メモ |

ログイン時、マスターパスワードから導出した鍵で `VerificationBlob` を復号し、パスワードの正否を検証します。

## 使い方

1. 初回起動時にマスターパスワード（8 文字以上）を設定
2. 次回以降、マスターパスワードでログイン（「記憶する」にチェックすると次回から自動ログイン）
3. 「プロジェクト」ボタンでプロジェクトを作成（例: `ClientA`, `Internal`）
4. 「追加」ボタンでエントリを登録
   - **プロジェクト**: どの案件・環境の認証情報か
   - **タイトル**: エントリ名（例: `RDS本番`, `Admin API Key`）
   - **タグ**: カンマ区切り（例: `aws, rds, production`）
   - **カテゴリ**: AWS / Database 等の種別
5. 左サイドバーでプロジェクト・カテゴリ・タグを組み合わせて絞り込み
6. 検索ボックスでタイトル・プロジェクト名・タグを横断検索
7. 一覧からエントリを選択し、詳細パネルで内容確認・コピー
8. 「ログアウト」でセッション鍵をメモリから消去

### 整理の考え方

| 項目 | 用途例 |
|------|--------|
| プロジェクト | `ClientA`, `SideProject` — 案件・環境単位 |
| タイトル | `RDS本番`, `Deploy用IAM` — そのプロジェクト内の個別リソース |
| カテゴリ | AWS, Database — リソースの種類 |
| タグ | `aws`, `rds`, `prod` — 横断検索・フィルタ用 |

## 既知の制限

- 「マスターパスワードを記憶する」は Windows DPAPI による保護ですが、同一ユーザーでログインした場合は復号可能です。共用 PC では使用しないでください
- クリップボードは OS 共有リソースのため、コピー後 30 秒で消去を試みますが完全な消去は保証されません
- メモリダンプ攻撃への OS レベル対策（DPAPI 等）は未実装
- バックアップ・エクスポート機能は未実装

## プロジェクト構成

```
PasswordManager.sln
├── PasswordManager/          # WPF アプリケーション
└── PasswordManager.Tests/    # 暗号化サービスの単体テスト
```

## ライセンス

MIT（必要に応じて変更してください）
