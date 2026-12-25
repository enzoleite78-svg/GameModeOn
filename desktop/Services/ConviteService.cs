// ======================================================================================================
//  ARQUIVO: Services/ConviteService.cs
//  PEGOU O CONTROLE, VIROU CONSOLE (3.4.49). Ligou o controle na area de trabalho: aviso "segure Start para entrar no modo X" por 9 s. Controle desligado ha 5 min com um modo ativo: pergunta se quer voltar (Views/VoltarWindow.cs). NUNCA restaura sozinho.
//  Nao aparece: com modo ativo, com o Windows bloqueado, com algo em tela cheia ou feito para controle na frente (GameModeLauncher incluido), se o controle so "piscou" a conexao, mais de uma vez a cada 10 min, nem para o controle que ja estava ligado quando o app abriu.
//  Teste: GMH_CONVITE_TESTE=1 mostra o convite 3 s depois de abrir; segurar Start so escreve no registro (nao ativa modo nenhum).
// ======================================================================================================
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GameModeOn.Core;
using GameModeOn.Views;

namespace GameModeOn.Services
{
    public static class ConviteService
    {
        const int JanelaMs = 9000, SegurarMs = 900;
        static readonly bool _teste = Environment.GetEnvironmentVariable("GMH_CONVITE_TESTE") == "1";
        // interfaces de sofá: com elas na frente e o controle desligado, a pessoa provavelmente parou de jogar
        static readonly string[] TelasDeSofa = { "steam", "steamwebhelper", "playnite.fullscreenapp", "bigbox", "es-de", "gamemodelauncher" };
        static DateTime _aberto, _saiuEm = DateTime.MinValue, _ultimo = DateTime.MinValue;
        static CancellationTokenSource _espera;
        static int _convidando;

        public static void Iniciar(GamepadService g)
        {
            _aberto = DateTime.UtcNow;
            g.ConexaoMudou += AoMudar;
            if (_teste) Task.Run(async () => { await Task.Delay(3000); await Convidar(); });
        }

        static void AoMudar(bool ligado)
        {
            var agora = DateTime.UtcNow;
            _espera?.Cancel(); _espera = null;
            if (!ligado)
            {
                _saiuEm = agora;
                if (ConfigService.Atual.ConvidarControle && ModeService.ModoAtivoId != "") { _espera = new(); _ = EsperarParaVoltar(_espera.Token); }
                return;
            }
            VoltarWindow.Fechar();
            if ((agora - _aberto).TotalSeconds < 6 || (agora - _saiuEm).TotalSeconds < 60 || (agora - _ultimo).TotalMinutes < 10) return;
            _ = Task.Run(Convidar);
        }

        static bool Pode()
        {
            if (!ConfigService.Atual.ConvidarControle || ModeService.ModoAtivoId != "" || ModeService.Ocupado || ModeService.ModoPadrao() == null) return false;
            if (SystemService.Bloqueado() && !_teste) return false;
            var f = ModoMouseService.NaFrente();
            if (f.nome.Length == 0 && !_teste) return false;   // protetor de tela: ninguem veria o convite
            return !f.telaCheia && !f.feitoParaControle;
        }

        static async Task Convidar()
        {
            if (Interlocked.Exchange(ref _convidando, 1) == 1) return;
            try
            {
                await Task.Delay(1200);   // o controle ainda está acordando
                if (!Pode()) return;
                var modo = ModeService.ModoPadrao();
                _ultimo = DateTime.UtcNow;
                ToastWindow.Mostrar("Vamos jogar?", AtalhosControle.Rotular("Segure {Start} para entrar no modo “") + modo.Nome + "”", "🎮", JanelaMs);
                var desde = new DateTime[4]; var livre = new bool[4];
                for (var fim = DateTime.UtcNow.AddMilliseconds(JanelaMs); DateTime.UtcNow < fim; await Task.Delay(40))
                    for (int i = 0; i < 4; i++)
                    {
                        if (!GamepadService.Tudo(i, out int b, out _, out _)) { livre[i] = false; continue; }
                        if (!livre[i]) { livre[i] = b == 0; continue; }
                        if (b != (int)Botao.Start) { desde[i] = default; continue; }
                        if (desde[i] == default) { desde[i] = DateTime.UtcNow; continue; }
                        if ((DateTime.UtcNow - desde[i]).TotalMilliseconds < SegurarMs) continue;
                        if (!Pode()) return;
                        Log.Info("Convite aceito: " + modo.Nome);
                        if (!_teste) ModeService.Ativar(modo.Id);
                        return;
                    }
            }
            catch (Exception ex) { Log.Warn("Convite: " + ex.Message); }
            finally { Interlocked.Exchange(ref _convidando, 0); }
        }

        static async Task EsperarParaVoltar(CancellationToken ct)
        {
            try
            {
                await Task.Delay(TimeSpan.FromMinutes(5), ct);
                while (!ct.IsCancellationRequested && ModeService.ModoAtivoId != "")
                {
                    if (ConfigService.Atual.ConvidarControle && !ModeService.Ocupado && !SystemService.Bloqueado() && !Ocupada())
                    {
                        var m = ConfigService.Perfil.Modos.FirstOrDefault(x => x.Id == ModeService.ModoAtivoId);
                        if (m != null) VoltarWindow.Perguntar(m.Nome);
                        return;   // uma vez só; se a pessoa ignorar, não insiste
                    }
                    await Task.Delay(TimeSpan.FromMinutes(1), ct);
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { Log.Warn("Pergunta de voltar: " + ex.Message); }
        }

        /// <summary>Tem jogo ou emulador aberto, ou um filme em tela cheia: não incomoda.</summary>
        static bool Ocupada()
        {
            var f = ModoMouseService.NaFrente();
            if (f.telaCheia && !TelasDeSofa.Contains(f.nome)) return true;
            var jogos = HdrJogosService.Jogos();
            foreach (var p in Process.GetProcesses())
                using (p)
                    try { if (ControlesExtras.EhEmulador(p.ProcessName.ToLowerInvariant()) || HdrJogosService.JogoDoProcesso(p.ProcessName, ProcessService.CaminhoDoProcesso(p.Id), jogos) != null) return true; } catch { }
            return false;
        }
    }
}
