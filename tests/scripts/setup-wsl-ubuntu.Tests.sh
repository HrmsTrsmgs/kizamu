#!/usr/bin/env bash
set -eu

source_file="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../.." && pwd)/scripts/setup-wsl-ubuntu.sh"
bash_bin="$(command -v bash)"
grep_bin="$(command -v grep)"
sandbox="$(mktemp -d /tmp/kizamu-setup-test.XXXXXXXX)"
# テストが作成した一時領域だけを削除する。
if [[ "$sandbox" != /tmp/kizamu-setup-test.* ]]; then
    echo 'テスト用一時領域が不正です。' >&2
    exit 1
fi
trap 'rm -rf -- "$sandbox"' EXIT
mockbin="$sandbox/bin"
mkdir -p "$mockbin"

# 実パッケージ管理・通信・サービス起動を行わず、引数と結果だけを記録する。
cat > "$sandbox/mock" <<'MOCK'
#!/bin/bash
set -eu
command="${0##*/}"
line="$command"
for argument in "$@"; do
    line+=" ${argument//"$TEST_ROOT"/<fixture>}"
done
printf '%s\n' "$line" >> "$TEST_ROOT/events"
case "$command" in
    ps)
        printf '%s\n' "$TEST_PROCESS"
        ;;
    dpkg-query)
        if [[ $# != 3 || "$1" != -W || "$2" != '-f=${Status}' ]]; then
            exit 99
        fi
        case "$TEST_SCENARIO/$3" in
            installed/docker-ce|conflict/containerd)
                printf 'install ok installed'
                ;;
            status-nonzero/docker-ce)
                printf 'install ok installed'
                echo 'dpkg-query diagnostic' >&2
                exit 9
                ;;
            */docker-doc)
                printf 'deinstall ok config-files'
                ;;
            *)
                echo 'dpkg-query diagnostic' >&2
                exit 1
                ;;
        esac
        ;;
    apt-get)
        printf '%s \n' "$line"
        if [[ "$TEST_SCENARIO" == apt-failure && "$1" == update ]]; then
            exit 7
        fi
        ;;
    dpkg)
        printf 'amd64\n'
        ;;
    systemctl|docker)
        printf '%s \n' "$line"
        ;;
    install|curl|chmod)
        # ファイルの出力先とコマンド引数を記録するだけで実操作はしない。
        ;;
    *)
        echo "予期しない代役コマンド: $command" >&2
        exit 99
        ;;
esac
MOCK
for command in ps dpkg-query apt-get dpkg install curl chmod systemctl docker; do
    cp "$sandbox/mock" "$mockbin/$command"
    chmod +x "$mockbin/$command"
done
# 判定用のgrepだけは標準コマンドを実行する。その他は隔離したPATHから実行する。
printf '#!/bin/bash\nexec %q "$@"\n' "$grep_bin" > "$mockbin/grep"
chmod +x "$mockbin/grep"

# 指定された条件で、パッケージ管理・サービス起動などの実操作を行わない隔離されたセットアップを実行し、結果を照合する。
# 引数1はケース名、2は期待終了コード、3・4は期待する標準出力・標準エラー、
# 5はDockerのリポジトリ設定を生成するか（yes/no）。残りは期待する呼び出し順序。
# 終了コード・呼び出し・出力・生成ファイルのいずれかが期待と異なれば終了コード1で失敗する。
run_case() {
    local scenario="$1" expected_status="$2" expected_output="$3" expected_error="$4" repo_expected="$5"
    shift 5
    local fixture="$sandbox/$scenario"
    mkdir -p "$fixture/apt/keyrings" "$fixture/apt/sources.list.d"
    local os=ubuntu process=systemd
    if [[ "$scenario" == non-ubuntu ]]; then os=debian; fi
    if [[ "$scenario" == no-systemd ]]; then process=init; fi
    printf 'ID=%s\nVERSION_CODENAME=noble\n' "$os" > "$fixture/os-release"
    # OS設定の絶対パスを専用の一時領域へ置換し、実/etcへの書き込みを防ぐ。
    sed -e "s|/etc/os-release|$fixture/os-release|g" -e "s|/etc/apt/|$fixture/apt/|g" "$source_file" > "$fixture/setup.sh"
    if grep -v '^#!' "$fixture/setup.sh" | grep -Eq '(^|[[:space:];|&])/(etc|usr|bin|sbin|var)/'; then
        echo '隔離されていない絶対パスが残っています。' >&2
        exit 1
    fi
    : > "$fixture/events"
    local status=0
    if PATH="$mockbin" TEST_ROOT="$fixture" TEST_SCENARIO="$scenario" TEST_PROCESS="$process" "$bash_bin" "$fixture/setup.sh" > "$fixture/stdout" 2> "$fixture/stderr"; then
        status=0
    else
        status=$?
    fi
    if [[ "$status" != "$expected_status" ]]; then
        printf '%s: 終了コードの期待値%s、実際%s\n' "$scenario" "$expected_status" "$status" >&2
        cat "$fixture/stderr" >&2
        exit 1
    fi
    local events expected_events
    events="$(<"$fixture/events")"
    expected_events="$(printf '%s\n' "$@")"
    if [[ "$events" != "$expected_events" ]]; then
        printf '%s: 呼び出し順序または引数が異なります。\n期待:\n%s\n実際:\n%s\n' "$scenario" "$expected_events" "$events" >&2
        exit 1
    fi
    if [[ "$(<"$fixture/stdout")" != "$expected_output" || "$(<"$fixture/stderr")" != "$expected_error" ]]; then
        printf '%s: 標準出力または標準エラーが異なります。\n' "$scenario" >&2
        exit 1
    fi
    local list="$fixture/apt/sources.list.d/docker.list"
    if [[ "$repo_expected" == yes ]]; then
        if [[ ! -f "$list" || "$(<"$list")" != "deb [arch=amd64 signed-by=$fixture/apt/keyrings/docker.asc] https://download.docker.com/linux/ubuntu noble stable" ]]; then
            echo 'リポジトリ設定の内容が異なります。' >&2
            exit 1
        fi
    elif [[ -e "$list" ]]; then
        echo '不要なリポジトリ設定が生成されました。' >&2
        exit 1
    fi
    printf '%s: 成功\n' "$scenario"
}

checks=(
    'ps -p 1 -o comm='
    'dpkg-query -W -f=${Status} docker-ce'
)
conflict_queries=(
    'dpkg-query -W -f=${Status} docker.io'
    'dpkg-query -W -f=${Status} docker-doc'
    'dpkg-query -W -f=${Status} docker-compose'
    'dpkg-query -W -f=${Status} podman-docker'
    'dpkg-query -W -f=${Status} containerd'
    'dpkg-query -W -f=${Status} runc'
)
setup=(
    'apt-get update'
    'apt-get install -y --no-upgrade ca-certificates curl'
    'install -m 0755 -d <fixture>/apt/keyrings'
    'curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o <fixture>/apt/keyrings/docker.asc'
    'chmod a+r <fixture>/apt/keyrings/docker.asc'
    'dpkg --print-architecture'
    'apt-get update'
)
final=(
    'apt-get install -y --no-upgrade docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin'
    'systemctl enable --now docker'
    'docker version'
    'docker compose version'
)
final_output="$(printf '%s \n' "${final[@]}")"
setup_output="$(printf '%s \n' "${setup[0]}" "${setup[1]}" "${setup[6]}")"

run_case installed 0 "$final_output" '' no "${checks[@]}" "${final[@]}"
run_case status-nonzero 0 "$final_output" '' no "${checks[@]}" "${final[@]}"
run_case conflict 1 '' '競合する可能性のあるパッケージがインストールされています: containerd' no "${checks[@]}" "${conflict_queries[@]:0:5}"
run_case missing 0 "$setup_output"$'\n'"$final_output" '' yes "${checks[@]}" "${conflict_queries[@]}" "${setup[@]}" "${final[@]}"
run_case apt-failure 7 'apt-get update ' '' no "${checks[@]}" "${conflict_queries[@]}" "${setup[0]}"
run_case non-ubuntu 1 '' 'このスクリプトはUbuntu用です。' no
run_case no-systemd 1 '' 'Dockerの起動にはWSLでsystemdを有効にしてください。' no "${checks[0]}"
