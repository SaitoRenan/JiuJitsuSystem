# Demonstração na internet: o site e o banco juntos, em uma imagem só.
# O disco da hospedagem grátis é apagado quando o site dorme, então os dados sempre voltam ao exemplo.
# Para um campeonato de verdade, use o Dockerfile da raiz com um banco separado.

# 1) Compila com o SDK completo
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS compilar
WORKDIR /app
COPY web/*.csproj web/
RUN dotnet restore web
COPY web/ web/
RUN dotnet publish web -c Release -o /pronto

# 2) O site mais o MariaDB, que entende os mesmos comandos do MySQL
FROM mcr.microsoft.com/dotnet/aspnet:10.0
RUN apt-get update && apt-get install -y --no-install-recommends mariadb-server-core mariadb-client-core && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=compilar /pronto .
COPY demo/iniciar.sh .
RUN mkdir /dados && chown app /dados
USER app
RUN mariadb-install-db --no-defaults --datadir=/dados --auth-root-authentication-method=normal --skip-test-db > /dev/null
# O banco só atende por um arquivo dentro da imagem. Ninguém de fora chega nele.
# As contas "visitante", "mesa" e "atleta" são públicas de propósito: quem abre a demonstração pode testar tudo.
ENV ASPNETCORE_FORWARDEDHEADERS_ENABLED=true \
    Demonstracao=true \
    Admin__Usuario=visitante \
    Admin__Senha=visitante \
    DOTNET_gcServer=0 \
    ConnectionStrings__Banco="Server=/tmp/banco.sock;Protocol=unix;User=root;Database=jiujitsu;Maximum Pool Size=15"
EXPOSE 8080
CMD ["sh", "iniciar.sh"]
