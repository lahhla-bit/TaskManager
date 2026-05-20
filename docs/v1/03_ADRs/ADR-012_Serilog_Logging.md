# ADR-012 — Serilog para Logging Estruturado em Arquivo

**Status:** Aceito<br/>
**Data:** 2026-05<br/>
**Autora:** Lais Costa

---

## Contexto

O backend precisa registrar erros e eventos críticos de forma que possam ser inspecionados em produção sem exigir acesso direto ao processo ou ao stdout do contêiner.<br/>
O logging nativo do ASP.NET Core (via `ILogger`) por padrão não persiste logs em arquivo, ele escreve no stdout, que é efêmero em contêineres Docker sem configuração adicional.

Em cenários de diagnóstico de problemas em produção, acesso ao stdout exige `docker logs` com privilégios no host ou integração com um sistema de coleta de logs. Um arquivo de log local acessível via volume Docker é uma alternativa mais simples e imediata para ambientes de pequeno porte.

---

## Decisão

O **Serilog** foi adotado como provedor de logging estruturado, configurado com saída exclusiva para arquivo via rolling diário.

### Configuração implementada

```csharp
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Error()
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Error)
    .Enrich.FromLogContext()
    .WriteTo.File(
        "logs/taskmanager-.txt",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 7,
        outputTemplate:
            "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();
```

### Especificações

| Parâmetro | Valor |
|---|---|
| Nível mínimo global | `Error` |
| Nível mínimo EF Core | `Error` |
| Destino | Arquivo em `logs/taskmanager-YYYYMMDD.txt` |
| Rolling | Diário (um arquivo por dia) |
| Retenção | 7 arquivos (7 dias) |
| Template | `[timestamp nível] mensagem\nexception` |
| Enriquecimento | `FromLogContext()` inclui propriedades adicionadas com `LogContext.PushProperty` |

### Acesso aos logs em produção

Os logs são persistidos em `/app/logs/` dentro do contêiner da API.<br/>
Um bind mount no Docker Compose mapeia esse diretório para `./logs` no host:

```yaml
api:
  volumes:
    - ./logs:/app/logs
```

Isso permite inspecionar os logs diretamente no servidor sem entrar no contêiner.

### Integração com o host do ASP.NET Core

O Serilog substitui completamente o provedor de logging padrão do ASP.NET Core via `UseSerilog()`:

```csharp
Host.CreateDefaultBuilder(args)
    .UseSerilog()
    .ConfigureWebHostDefaults(...)
```

Os logs internos do ASP.NET Core e do EF Core também são filtrados pelo nível `Error`, reduzindo o ruído nos arquivos de log.

---

## Consequências

**Positivas:**

- Logs de erro persistidos em arquivo, acessíveis via bind mount Docker sem necessidade de acesso ao stdout do contêiner
- Rolling diário com retenção de 7 dias gerencia automaticamente o espaço em disco
- O nível `Error` filtra logs informativos desnecessários, mantendo os arquivos focados em problemas reais
- Serilog é amplamente adotado no ecossistema .NET, com extensa documentação e suporte a múltiplos destinos (Elasticsearch, Seq, Splunk) sem alteração do código

**Negativas:**

- Logs apenas em nível `Error`. Eventos informativos de auditoria (logins, criações de tarefa) não são registrados em arquivo, presentes apenas em eventos `LogInformation` que passam pelo `Console` sink, não configurado aqui
- Logs em arquivo local não escalam para ambientes multi-instância, em múltiplas réplicas, os logs ficam em arquivos diferentes em cada contêiner
- Para observabilidade avançada, seria necessário adicionar um sink centralizado (Seq, Loki, ELK), configuração atual é adequada para ambientes de pequeno porte

---

## Alternativas Consideradas

| Alternativa | Motivo da rejeição |
|---|---|
| Logging padrão do ASP.NET Core (stdout) | Exige infraestrutura de coleta (FluentBit, CloudWatch Logs) para persistência |
| NLog | Solução igualmente válida, mas Serilog tem API mais expressiva com LINQ-style configuration e é mais popular no ecossistema .NET moderno |
| Seq (servidor de logs) | Ideal para ambientes maiores com múltiplas instâncias, adiciona um serviço a mais para um sistema de pequeno porte |
| Application Insights (Azure) | Dependência de plataforma proprietária, inadequado para um sistema independente de provedor |

---

*ADR-012 última revisão em 2026-05-19*
