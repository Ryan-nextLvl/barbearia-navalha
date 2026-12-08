using System.Text.RegularExpressions;

namespace BarbeariaApp.Tests;

public class PaginaTests
{
    // Parte da pasta deste arquivo, e não da pasta da compilação, que pode ficar fora do repositório.
    private static string Ler(string relativo, [System.Runtime.CompilerServices.CallerFilePath] string aqui = "")
    {
        var pasta = new DirectoryInfo(Path.GetDirectoryName(aqui)!);
        while (pasta is not null && !File.Exists(Path.Combine(pasta.FullName, "BarbeariaApp.slnx")))
            pasta = pasta.Parent;
        return File.ReadAllText(Path.Combine(pasta!.FullName, relativo));
    }

    [Fact]
    public void A_pagina_nao_tem_script_embutido_que_a_politica_de_seguranca_bloquearia()
    {
        var html = Ler("src/BarbeariaApp.Web/wwwroot/index.html");

        var semSrc = Regex.Matches(html, @"<script(?![^>]*\bsrc=)[^>]*>", RegexOptions.IgnoreCase);
        var eventos = Regex.Matches(html, @"\son[a-z]+\s*=", RegexOptions.IgnoreCase);

        Assert.Empty(semSrc);
        Assert.Empty(eventos);
    }
}
