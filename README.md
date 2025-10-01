# Desafio Técnico - Microserviços de E-commerce

Esta é uma solução para o desafio técnico de arquitetura de microserviços, composta por um serviço de Estoque, um de Vendas e um API Gateway.

## Pré-requisitos

- .NET 8 SDK
- Docker Desktop

## Como Executar a Solução

1.  **Iniciar a Infraestrutura (Banco de Dados e RabbitMQ)**
    Na pasta raiz do projeto, execute o seguinte comando para iniciar os contêineres do SQL Server e do RabbitMQ:
    ```bash
    docker-compose up -d
    ```

2.  **Iniciar os Microserviços**
    Abra 3 terminais separados e execute os seguintes comandos, um em cada terminal:

    * **Terminal 1 (Serviço de Estoque):**
      ```bash
      cd Estoque.API
      dotnet run
      ```

    * **Terminal 2 (Serviço de Vendas):**
      ```bash
      cd Vendas.API
      dotnet run
      ```

    * **Terminal 3 (API Gateway):**
      ```bash
      cd ApiGateway
      dotnet run
      ```

    Ao final, a aplicação estará acessível através do API Gateway em `http://localhost:5000`.

## Testando a Aplicação (Fluxo Básico)

1.  **Autenticação:** Faça um `POST` para `http://localhost:5000/login` com o corpo:
    ```json
    {
        "username": "usuario",
        "password": "senha"
    }
    ```
    Copie o token JWT retornado.

2.  **Cadastrar Produto:** Faça um `POST` para `http://localhost:5000/estoque/produtos` (usando o Bearer Token) com um corpo para criar um produto.

3.  **Criar Pedido:** Faça um `POST` para `http://localhost:5000/vendas/pedidos` (usando o Bearer Token) com o `produtoId` e a `quantidade` desejada.

4.  **Verificar Estoque:** Faça um `GET` para `http://localhost:5000/estoque/produtos/{id}` para confirmar que a quantidade em estoque foi atualizada.