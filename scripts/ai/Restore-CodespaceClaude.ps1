#Requires -Version 7.0
<#
.SYNOPSIS
Codespaceで止まったClaude Codeの会話を、Remote Controlにつなぎ直します。
.DESCRIPTION
KizamuのCodespaceが停止していれば起動し、中のtmuxでClaude Codeの会話を再開します。
Remote Controlが有効になったことを確認して終了します。対象の会話がtmuxで動いていれば、新しく起動しません。
前提として、ghの認証にcodespaceスコープがあり、CodespaceのClaude Codeがログイン済みである必要があります。
会話はCodespaceが停止するまで動き続けます。
.PARAMETER CodespaceName
対象のCodespace名。省略できるのは、KizamuのCodespaceが1つだけの場合です。
.PARAMETER SessionId
再開する会話のID。省略すると、最後に使った会話を再開します。
.EXAMPLE
./scripts/ai/Restore-CodespaceClaude.ps1
.EXAMPLE
./scripts/ai/Restore-CodespaceClaude.ps1 -CodespaceName <Codespace名> -SessionId <会話のID>
#>
[CmdletBinding()]
param(
    [ValidatePattern('^[A-Za-z0-9-]+$')]
    [string]$CodespaceName,

    [Nullable[guid]]$SessionId
)

$ErrorActionPreference = 'Stop'
$OutputEncoding = [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)

if (-not $CodespaceName) {
    $json = gh codespace list --json name,displayName,repository,state
    if ($LASTEXITCODE -ne 0) {
        throw 'Codespaceの一覧を取得できませんでした。ghの認証にcodespaceスコープがあるか確認してください。'
    }
    $codespaces = @($json | ConvertFrom-Json | Where-Object repository -Like '*/kizamu')
    if ($codespaces.Count -ne 1) {
        $names = $codespaces | ForEach-Object { "$($_.name)（$($_.displayName)、$($_.state)）" }
        throw "対象のCodespaceを1つに決められません。-CodespaceNameで指定してください。候補: $($names -join '、')"
    }
    $CodespaceName = $codespaces[0].name
}

$tmuxName = $SessionId ? "claude-$SessionId" : 'claude'
$resumeOption = $SessionId ? "--resume $SessionId" : '--continue'
$remoteScript = @"
echo CONNECTED
export LANG=C.UTF-8
if ! tmux has-session -t '=$tmuxName' 2>/dev/null; then
  tmux -u new-session -d -s '$tmuxName' -x 140 -y 45 -c /workspaces/kizamu "bash -lc 'claude $resumeOption'"
fi
for i in `$(seq 40); do
  screen=`$(tmux capture-pane -p -S - -t '=${tmuxName}:' 2>/dev/null) || { echo CLAUDE_EXITED; exit 0; }
  case "`$screen" in *'/rc active'*) echo RC_ACTIVE; exit 0;; esac
  sleep 1
done
printf '%s\n' "`$screen" | grep -v '^[[:space:]]*`$' | tail -15
"@

# 停止中のCodespaceは接続時に起動する。SSHサーバーの準備が整うまでは接続に失敗するため、つながるまで試す。
$deadline = [DateTime]::UtcNow.AddMinutes(4)
do {
    $output = $remoteScript | gh codespace ssh -c $CodespaceName -- 'tr -d "\r" | bash -l' 2>&1 | Out-String
    $connected = $output -match '(?m)^CONNECTED\s*$'
    if (-not $connected) {
        Start-Sleep -Seconds 5
    }
} until ($connected -or [DateTime]::UtcNow -ge $deadline)

if (-not $connected) {
    throw "Codespaceに接続できませんでした。`n$output"
}
if ($output -match '(?m)^CLAUDE_EXITED\s*$') {
    throw 'Claude Codeがすぐに終了しました。再開できる会話があるか、ログイン済みかを確認してください。'
}
if ($output -notmatch '(?m)^RC_ACTIVE\s*$') {
    throw "Claude Codeは起動しましたが、Remote Controlが有効になりませんでした。`n$output"
}
Write-Output "$CodespaceName の会話をRemote Controlにつなぎ直しました。"
