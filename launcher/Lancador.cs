// Sobe o banco, inicia a API e abre o Swagger. Fechar a janela encerra a API.
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Threading;

class Lancador
{
    const int Porta = 5044; // a mesma do perfil "http" em launchSettings.json
    static readonly string Url = "http://localhost:" + Porta + "/swagger";

    static int Main()
    {
        Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
        if (ApiNoAr()) { Process.Start(Url); return 0; }
        try
        {
            using (var banco = Iniciar("docker", "compose up -d --wait"))
            {
                banco.WaitForExit();
                if (banco.ExitCode != 0)
                    return Falhar("O banco não subiu. O Docker Desktop está aberto e o arquivo .env existe?");
            }
            using (var api = Iniciar("dotnet", "run --project src/Estoque.Api --launch-profile http"))
            {
                while (!api.HasExited && !ApiNoAr()) Thread.Sleep(500);
                if (api.HasExited) return Falhar("A API não iniciou. Veja as mensagens acima.");
                Process.Start(Url);
                api.WaitForExit();
                return api.ExitCode;
            }
        }
        catch (Win32Exception e)
        {
            return Falhar("Não foi possível executar o docker ou o dotnet: " + e.Message);
        }
    }

    static Process Iniciar(string programa, string argumentos)
    {
        return Process.Start(new ProcessStartInfo(programa, argumentos) { UseShellExecute = false });
    }

    static bool ApiNoAr()
    {
        try { using (new TcpClient("localhost", Porta)) return true; }
        catch (SocketException) { return false; }
    }

    static int Falhar(string mensagem)
    {
        Console.WriteLine();
        Console.WriteLine(mensagem);
        Console.WriteLine("Pressione Enter para fechar.");
        Console.ReadLine();
        return 1;
    }
}
