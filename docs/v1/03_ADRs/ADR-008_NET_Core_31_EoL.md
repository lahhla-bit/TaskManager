# ADR-008 — .NET Core 3.1 (End of Life) — Migração para .NET 10

**Status:** Resolvido em 2026-12. Migrado para .NET 10<br/>
**Data:** 2026-05<br/>
**Autora:** Lais Costa

> **Resolução (2026-12):** todos os projetos, as imagens Docker e o CI foram migrados para o **.NET 10 (LTS, suportado até novembro de 2028)**. O .NET 8 foi descartado porque seu suporte terminou em novembro de 2026.
>
> - O modelo `Startup.cs` + `Program.cs` foi mantido.
> - A única quebra de API foi na configuração de segurança do Swagger (Swashbuckle 10 / Microsoft.OpenApi 2).
> - `Microsoft.Bcl.Cryptography`, dependência transitiva do IdentityModel, foi fixada em uma versão sem a vulnerabilidade GHSA-jhxf-6qff-p2jg.
> - Nenhuma migration de banco foi necessária. Um banco criado pela versão 3.1 foi atualizado sem perda de dados.
>
> O texto abaixo registra a análise original, de 2026-05.

---

## Contexto

O backend do TaskManager foi desenvolvido em **.NET Core 3.1**, que atingiu **End of Life (EoL) em dezembro de 2022**.<br/>
Desde essa data, a Microsoft não disponibiliza mais patches de segurança nem atualizações de correção de bugs para o runtime ou o SDK dessa versão.

A situação atual implica que qualquer vulnerabilidade de segurança descoberta no runtime .NET Core 3.1 **não será corrigida**, expondo o sistema a riscos de segurança que não podem ser mitigados sem a atualização da plataforma.

---

## Situação Atual

| Aspecto | Estado |
|---|---|
| Versão em uso | .NET Core 3.1 (`netcoreapp3.1`) |
| Status de suporte | End of Life desde dezembro de 2022 |
| Patches de segurança | Indisponíveis |
| Imagem Docker base | `mcr.microsoft.com/dotnet/aspnet:3.1` |
| Testes de integração | Já rodando em .NET 10 (`net10.0`) |

A distinção entre os projetos é reveladora:

- `TaskManager.API`, `TaskManager.Application`, `TaskManager.Domain`, `TaskManager.Infrastructure`, `TaskManager.Tests`, todos em `netcoreapp3.1`
- `TaskManager.IntegrationTests` em `net10.0` (migrado para compatibilidade com `WebApplicationFactory`)

---

## Impacto

**Segurança:** Alto. O runtime não recebe mais patches de segurança. Vulnerabilidades como HTTP request smuggling, desserialização insegura e falhas de TLS não são corrigidas nesta versão.<br/>

**Operacional:** Médio. Algumas ferramentas e extensões de IDE já não oferecem suporte primário ao SDK 3.1.<br/>

**Compatibilidade:** Baixo. A API de programação entre .NET Core 3.1 e .NET 8/10 é altamente compatível. Quebras de API são mínimas e bem documentadas nos guias de migração da Microsoft.

---

## Decisão Atual

A versão .NET Core 3.1 foi mantida para a entrega do MVP, priorizando a velocidade de desenvolvimento e necessidade do cliente.<br/>
A migração para .NET 8 (LTS suportado até novembro de 2026) ou .NET 10 (STS) é obrigatória e deve ser planejada como próxima iteração prioritária.

---

## Plano de Migração Recomendado

```mermaid
flowchart LR
    A["Estado atual<br/>netcoreapp3.1"] --> B
    B["Migrar target<br/>net8.0 ou net10.0<br/>em todos os .csproj"] --> C
    C["Ajustar quebras<br/>de API mínimas<br/>(namespaces, APIs depreciadas)"] --> D
    D["Atualizar imagens Docker<br/>aspnet:3.1 → aspnet:8.0"] --> E
    E["Executar testes<br/>unitários + integração"] --> F
    F["Deploy em produção<br/>com .NET 8/10"]
```

**Itens de atenção na migração de 3.1 para 8:**

1. `Startup.cs` + `Program.cs`, o .NET 6+ introduziu minimal hosting. O padrão pode ser mantido ou migrado para o novo modelo
2. `IWebHostEnvironment` vs `IHostEnvironment` — unificado no .NET 6+
3. Atualizações de pacotes NuGet que requerem versões mínimas do target framework

A migração é estimada em baixo esforço (1–2 dias de trabalho) dada a alta compatibilidade entre versões.

---

## Recomendação

Migrar para **.NET 8 LTS** como próxima ação prioritária após a estabilização do MVP.<br/>
O .NET 8 é suportado até novembro de 2026, oferecendo margem adequada de segurança.<br/>
O .NET 10 é a versão atual, a migração direta para .NET 10 também é viável.

---

*ADR-008 última revisão em 2026-12-13*
