# 🏦 KRT.BANK - Account Management API

## 📋 Sobre o Projeto

API para gerenciamento de contas bancárias desenvolvida para o time de Onboarding do banco KRT. O sistema permite operações CRUD completas e utiliza mensageria para notificar outras áreas do banco sobre eventos importantes, além de cache para otimização de custos com consultas ao banco de dados.

## 🎯 Requisitos Atendidos

- ✅ CRUD completo de contas (Create, Read, Update, Delete)
- ✅ Mensageria com RabbitMQ para notificar áreas como prevenção à fraude e cartões
- ✅ Sistema de cache com Redis para reduzir custos de consultas ao banco
- ✅ Arquitetura Limpa (Clean Architecture) com separação de camadas
- ✅ Testes unitários e de integração
- ✅ Containerização com Docker Compose

### 🧱 Camadas e Responsabilidades

| Camada | Responsabilidade | Principais Componentes |
|--------|-----------------|----------------------|
| **Domain** | Regras de negócio centrais | Entidades (Account), Enums (AccountStatus), Eventos base |
| **Application** | Casos de uso da aplicação | DTOs, Interfaces, Services, Validações |
| **Infrastructure** | Implementações concretas | Repositories, Cache (Redis), Messaging (RabbitMQ) |

## 🚀 Tecnologias Utilizadas

| Tecnologia | Versão | Finalidade |
|------------|--------|------------|
| .NET | 8.0 | Framework principal |
| PostgreSQL | 15 | Banco de dados relacional |
| Entity Framework Core | 8.0 | ORM para acesso a dados |
| RabbitMQ | 3.12 | Message broker |
| Redis | 7 | Cache distribuído |
| Docker Compose | - | Orquestração de containers |
| xUnit | 2.6.2 | Framework de testes |
| Moq | 4.20.70 | Mocking para testes |
| FluentAssertions | 6.12.0 | Asserções para testes |

## 📦 Estrutura de Dados

### Entidade Account

```csharp
public class Account
{
    public Guid Id { get; set; }           // Identificador único
    public string Name { get; set; }       // Nome do titular
    public string CPF { get; set; }        // CPF do titular
    public AccountStatus Status { get; set; } // Status: Active/Inactive
}
```

Eventos de Domínio
AccountCreatedEvent - Disparado quando uma conta é criada

AccountUpdatedEvent - Disparado quando uma conta é atualizada

AccountDeletedEvent - Disparado quando uma conta é deletada

🔧 Configuração e Execução
📋 Pré-requisitos
 * .NET 8 SDK
 * Docker Desktop

🐳 Executando com Docker Compose


1.Clone o repositório

```
git clone https://github.com/seu-repositorio/KRT.BANK.git
cd KRT.BANK
```

2.Rode a build

```
docker-compose build
```

3.Suba a aplicação
```
docker-compose up -d
```


📝 Configuração (appsettings.json)
```
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=krt_bank;Username=krt_user;Password=krt_password",
    "Redis": "redis:6379"
  },
  "RabbitMq": {
    "HostName": "rabbitmq",
    "Port": 5672,
    "UserName": "guest",
    "Password": "guest",
    "ExchangeName": "bank.exchange",
    "QueueName": "bank.accounts",
    "RoutingKey": "account.events"
  }
}
```
