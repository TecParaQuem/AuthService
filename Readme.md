# AuthService – iLace

Serviço de autenticação e autorização do ecossistema iLace, construído como um microserviço independente com foco em segurança, rastreabilidade e escalabilidade.

---

# ✅ Objetivo

O AuthService é um microserviço independente, responsável por autenticação, autorização e segurança das requisições de usuários nos produtos digitais da plataforma iLace. Ele foi projetado para ser escalável, seguro e compatível com futuras integrações como Keycloak ou IdentityServer.

---

## 📌 Visão Geral

O `AuthService` é responsável por:

- Registro e autenticação de usuários via JWT.
- Renovação segura de tokens com refresh tokens criptografados.
- Controle de tentativas de login com proteção contra força bruta.
- Observabilidade e rastreabilidade com logging estruturado.
- Pronto para ser integrado a sistemas de IAM como Keycloak futuramente.

---

## 🛠️ Tecnologias

- **.NET 9**
- **ASP.NET Core**
- **PostgreSQL**
- **Redis**
- **Docker + Docker Compose**
- **GitHub Actions (CI/CD)**
- **Deploy via Render (Homologação em ambiente Linux)**
- **Serilog**
- **EF Core**
- **JWT**
---

## 🔧 Funcionalidades Entregues

| Funcionalidade                               | Status       |
|---------------------------------------------|--------------|
| Registro de usuário                         | ✅ Concluído |
| Login com JWT e Refresh Token               | ✅ Concluído |
| Refresh Token Rotativo + Criptografia       | ✅ Concluído |
| Autenticação via JWT                        | ✅ Concluído |
| Middleware global de logging                | ✅ Concluído |
| Proteção contra brute-force                 | ✅ Concluído |
| Tentativas limitadas por Redis              | ✅ Concluído |
| Logging estruturado (Serilog)               | ✅ Concluído |
| Tratamento de exceções customizado          | ✅ Concluído |
| Integração com PostgreSQL via EF            | ✅ Concluído |
| Integração com Redis                        | ✅ Concluído |
| Dockerização completa                       | ✅ Concluído |
| Deploy em ambiente de homologação           | ✅ Concluído |

---

## 🏗️ Funcionalidades em Desenvolvimento

| Funcionalidade                              | Status           | Previsão     |
|--------------------------------------------|------------------|--------------|
| 🔑 Endpoint "Esqueci minha senha"          | 🔄 Em andamento  | Abril/2025   |
| 🔑 Endpoint "Redefinir senha"              | 🔄 Em andamento  | Abril/2025   |
| 🔐 Validação de escopo e claims (RBAC)     | ⏳ Planejado      | Abril/2025   |
| 🧰 Criação de roles e perfis               | ⏳ Planejado      | Abril/2025   |
| 📊 Logs de tentativas anômalas             | ⏳ Planejado      | Abril/2025   |
| ☁️ Deploy automático (CI/CD completo)     | 🔄 Em andamento  | Abril/2025   |
| 🔏 Assinatura RSA dos tokens JWT           | ❌ Adiado        | (opcional)   |

---

## 🔐 Segurança

### ✅ Já Implementado:

- Autenticação por JWT com chave secreta forte
- Expiração e renovação de tokens com segurança reforçada
- Criptografia AES do Refresh Token em banco
- Middleware de proteção contra brute-force com Redis TTL
- Controle de tentativas de login com lockout por:
  - Redis (TTL e contagem por e-mail).
  - Identity (`AccessFailedCount` e lockout automático).
- Logging com correlação via **X-Request-ID**
- Controle de exceções e respostas seguras para falhas

### 🚧 Em Implementação:

- Validações de entrada (anti-XSS / SQL Injection)
- Headers HTTP de segurança (via middleware)
- Rate limiting por IP

---

## 🔄 Middlewares Implementados

- `UseCustomExceptionHandler()` — captura exceções não tratadas e retorna mensagens padronizadas.
- `UseRequestLogging()` — loga todas as requisições com status, tempo e rota.
- `UseRequestId()` — gera ou propaga o `X-Request-ID` para rastreabilidade de chamadas.

---

## 📊 Observabilidade

- **Serilog** para logs estruturados, com gravação em console e arquivos locais.
- **X-Request-ID** para rastreabilidade ponta a ponta entre serviços.
- Preparado para integração com ferramentas como **Datadog**, **Grafana Loki** ou **ELK Stack**.

---

## 🌐 Endpoints

| Método | Rota                            | Descrição                                         |
|--------|----------------------------------|---------------------------------------------------|
| POST   | `/api/auth/login`               | Login com e-mail e senha                          |
| POST   | `/api/auth/register`            | Registro de novo usuário                          |
| POST   | `/api/auth/refresh`             | Renovação de token JWT                            |
| POST   | `/api/auth/forgot-password`     | Envia token de recuperação de senha por e-mail    |
| POST   | `/api/auth/reset-password`      | Redefinição da senha com token de verificação     |

---

## ⚙️ Deploy e Execução

A aplicação está dockerizada. Para executar localmente:

```
docker compose up -d --build
```

## Acesse o Swagger:
```
http://localhost:5000/swagger
```

## 📂 Estrutura de Pastas

```
AuthService
│
├── AuthService.API               # WebAPI e endpoints
├── AuthService.Application       # Interfaces, DTOs, contratos
├── AuthService.Domain            # Entidades centrais do domínio
├── AuthService.Infrastructure    # Implementações, EF Core, Redis, Identity
├── AuthService.Common            # Logging, criptografia, helpers e middlewares
├── docker-compose.yml

```

## 📅 Próximos Passos Planejados

| Área            | Ação                                                                 |
|-----------------|----------------------------------------------------------------------|
| **Segurança**   | Implementar autenticação multifator (MFA)                            |
| **Segurança**   | Adicionar rate limiting com middleware personalizado                 |
| **IAM**         | Integração com Keycloak para federated identity                      |
| **Observabilidade** | Integração com Datadog, Grafana Loki ou ELK Stack             |
| **CI/CD**       | Finalizar o workflow de deploy contínuo com GitHub Actions           |
| **DevOps**      | Deploy contínuo via Render para ambiente de homologação              |
| **Testes**      | Adição de testes automatizados de integração com xUnit + Moq         |
| **Auditoria**   | Criação de tabela de logs sensíveis e auditoria de eventos críticos  |

---

## 🤝 Contribuidores

Este serviço foi idealizado e está sendo desenvolvido por:

- **Janaina Prudente Nascimento Viana**
- **Matheus Rocha Dias**
- **Vinícius Palomino Teixeira Wixak**

---
