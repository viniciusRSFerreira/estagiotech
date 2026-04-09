using EstagioTech.Api.Models;

namespace EstagioTech.Api.Data;

public static class SeedData
{
    public static void Initialize(AppDbContext context)
    {
        if (context.Jobs.Any())
        {
            return;
        }

        var jobs = new List<Job>
        {
            new()
            {
                Title = "Estágio em Engenharia de Software",
                Company = "Nubank",
                Logo = "NU",
                LogoColor = "#6B4FBB",
                Area = "dev",
                Mode = "hibrido",
                State = "SP",
                City = "São Paulo",
                Salary = 2800,
                Description = "Atue em problemas reais de engenharia e produto em uma empresa de tecnologia com alta escala.",
                Source = "Nubank Careers",
                Url = "https://nubank.com.br",
                PublishedAt = DateTime.UtcNow.Date,
                Featured = true,
                Stack = ["C#", ".NET", "SQL", "Docker"],
                Requirements = ["Cursando graduação em tecnologia", "Lógica de programação", "Vontade de aprender", "Boa comunicação"]
            },
            new()
            {
                Title = "Estágio em Engenharia de Dados",
                Company = "iFood",
                Logo = "IF",
                LogoColor = "#EA1D2C",
                Area = "dados",
                Mode = "hibrido",
                State = "SP",
                City = "Osasco",
                Salary = 2500,
                Description = "Apoie pipelines e análises em uma operação orientada por dados.",
                Source = "iFood Jobs",
                Url = "https://ifood.com.br",
                PublishedAt = DateTime.UtcNow.Date.AddDays(-1),
                Featured = false,
                Stack = ["Python", "SQL", "BigQuery"],
                Requirements = ["Conhecimento em SQL", "Interesse em dados", "Python básico", "Faculdade em andamento"]
            },
            new()
            {
                Title = "Estágio em Cloud & DevOps",
                Company = "Localiza",
                Logo = "LO",
                LogoColor = "#009B3A",
                Area = "infra",
                Mode = "hibrido",
                State = "MG",
                City = "Belo Horizonte",
                Salary = 2100,
                Description = "Participe da evolução de infraestrutura e automações internas.",
                Source = "Localiza Careers",
                Url = "https://localiza.com",
                PublishedAt = DateTime.UtcNow.Date.AddDays(-2),
                Featured = false,
                Stack = ["AWS", "Docker", "Terraform"],
                Requirements = ["Conhecimento básico em Linux", "Interesse em cloud", "Git básico", "Boa organização"]
            }
        };

        context.Jobs.AddRange(jobs);
        context.SaveChanges();
    }
}
