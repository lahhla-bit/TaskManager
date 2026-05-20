# ADR-004 — Nginx como Reverse Proxy e Servidor de SPA

**Status:** Aceito<br/>
**Data:** 2026-05<br/>
**Autora:** Lais Costa

---

## Contexto

O sistema é composto por duas partes que precisam ser acessíveis pelo usuário via navegador:

1. **Frontend SPA** (React): precisa ser servido como conteúdo estático com cache de longa duração
2. **Backend API** (.NET): precisa estar acessível pelo frontend via HTTP

Se o frontend e a API forem servidos em origens diferentes (domínios ou portas distintos), o navegador aplica a política de CORS, exigindo headers adicionais e requisições `OPTIONS` de preflight antes de cada chamada. Isso aumenta a latência e adiciona complexidade de configuração.

---

## Decisão

O **Nginx 1.27** foi adotado como servidor único que:

1. Serve os arquivos estáticos compilados do SPA React diretamente do sistema de arquivos
2. Faz proxy reverso de todas as requisições em `/api/*` para o backend .NET na porta 8080
3. Coloca frontend e API no **mesmo origin** (mesmo domínio e porta 80), eliminando CORS em produção

### Configuração de Roteamento

| Path | Comportamento | Detalhes |
|---|---|---|
| `/api/*` | Proxy reverso para `http://api:8080` | Repassa headers, preserva IP real via `X-Real-IP` |
| `/*` (assets com hash) | Serve estático do disco com cache de 1 ano | `Cache-Control: public, max-age=31536000, immutable` |
| `/*` (rotas React) | Retorna `index.html` | Fallback `try_files` para React Router funcionar em deep links |

### Eliminação de CORS em Produção

Em produção, o middleware CORS do ASP.NET Core **não é ativado**:

- O `app.UseCors()` é condicional: `if (env.IsDevelopment()) app.UseCors("AllowFrontend")`
- A lista de `AllowedOrigins` existe exclusivamente em `appsettings.Development.json` e **não está presente** em `appsettings.json` (base de produção)
- O navegador não emite preflight para requisições same-origin, então nenhum header CORS é necessário

Em desenvolvimento, o frontend roda no servidor de desenvolvimento do Vite (porta 5173), que é uma origin diferente da API (porta 8080). Nesse cenário, o CORS é necessário e é configurado via `appsettings.Development.json`.

### Diagrama de Roteamento

```mermaid
flowchart TD
    BROWSER["Navegador :80"] --> NGINX

    subgraph NGINX["Nginx :80"]
        R1{Path?}
        R1 -->|"/api/*"| PROXY["Proxy → api:8080"]
        R1 -->|"/*.js /*.css /*.svg (hash)"| STATIC["Serve estático<br/>Cache 1 ano"]
        R1 -->|"/* (qualquer outra rota)"| FALLBACK["try_files → index.html<br/>(React Router)"]
    end

    PROXY --> API["Backend .NET :8080"]
```

---

## Consequências

**Positivas:**

- SPA e API no mesmo origin, nenhuma configuração de CORS necessária em produção, sem overhead de preflight
- Nenhuma origin de desenvolvimento exposta no ambiente de produção
- Compressão gzip aplicada pelo Nginx reduz o tamanho dos assets transferidos
- Cache de longa duração para assets com hash de conteúdo no nome garante que navegadores recarreguem apenas o que mudou
- O fallback `try_files` permite que o React Router gerencie rotas de forma transparente

**Negativas:**

- Em desenvolvimento local, o desenvolvedor precisa de dois processos: Vite dev server (frontend) e a API .NET separadamente, com CORS configurado entre eles
- Qualquer alteração nas regras de roteamento do Nginx exige rebuild da imagem Docker do frontend
- Sem HTTPS configurado no Nginx, todo o tráfego em produção é HTTP, débito técnico DT-002

---

## Alternativas Consideradas

| Alternativa | Motivo da rejeição |
|---|---|
| Servir o frontend diretamente da API .NET | Acopla o servidor web ao processo da API, perde os benefícios de cache e compressão otimizados do Nginx |
| Caddy como reverse proxy | Possui configuração mais simples e HTTPS automático, mas menor adoção na equipe e menor quantidade de exemplos |
| Traefik | Mais adequado para orquestração com Kubernetes, complexidade desnecessária para Docker Compose |
| Configurar CORS na API para produção | Funcionaria, mas expõe origins no servidor e adiciona overhead de preflight em cada chamada cross-origin |

---

*ADR-004 última revisão em 2026-05-19*
