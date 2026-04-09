# EstagioTech

EstagioTech e uma aplicacao full stack para agregacao e exibicao de vagas de estagio em tecnologia. O projeto combina crawlers no backend com uma interface web leve para busca, filtros, visualizacao de detalhes e salvamento de vagas.

## Funcionalidades

- Crawler de vagas com multiplas fontes:
  - Programathor
  - Nube
- Filtros por area, modalidade e estado
- Busca textual por vaga, empresa ou tecnologia
- Salvamento local de vagas favoritas
- Estatisticas resumidas no dashboard
- Normalizacao e limpeza de dados vindos dos crawlers

## Tecnologias

### Backend

- C#
- .NET
- Entity Framework Core
- SQLite

### Frontend

- HTML
- CSS
- JavaScript

## Como rodar o projeto

### Backend

Entre na pasta do backend e execute:

```bash
dotnet run
```

### Frontend

Abra o arquivo [frontend/index.html](./frontend/index.html) no navegador.

## Observacoes

- Os crawlers podem sofrer bloqueios, mudancas de layout ou respostas parciais das fontes.
- O sistema possui fallbacks para continuar funcionando mesmo quando uma fonte falha ou retorna dados incompletos.

## Proximos passos

- Adicionar novas fontes de vagas
- Evoluir o layout e a experiencia visual
- Publicar a aplicacao com deploy do frontend e da API
