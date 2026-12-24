#!/bin/sh
# Liga o banco com pouca memória, espera ele ficar pronto e abre o site.
mariadbd --no-defaults --datadir=/dados --socket=/tmp/banco.sock --pid-file=/tmp/banco.pid \
    --skip-networking --skip-log-bin --performance-schema=OFF --innodb-buffer-pool-size=32M --max-connections=25 &

for i in $(seq 60); do [ -S /tmp/banco.sock ] && break; sleep 0.5; done
export ASPNETCORE_HTTP_PORTS=${PORT:-8080}
exec dotnet JiuJitsuSystem.Web.dll
