// ======================================================================================================
//  ARQUIVO: Services/BateriaService.cs
//  AVISO DE BATERIA FRACA do controle (3.4.49). A cada 5 min, com um controle ligado, LE a bateria (ControlesExtras: porcentagem do G7 Pro e do Ultimate 2, nivel do Windows nos outros) e avisa uma vez em "baixa" (20%) e uma em "acabando" (7%).
//  So le: nada e gravado no controle. Evento Fraca -> ControlServer manda para o celular. Teste: GMH_EXTRAS_TESTE + GMH_EXTRAS_BATERIA.
// ======================================================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GameModeOn.Core;
using GameModeOn.Views;

namespace GameModeOn.Services
{
    public static class BateriaService
    {
        const int Baixa = 20, Acabando = 7;
        static Timer _timer;
        static readonly Dictionary<string, int> _avisado = new();   // controle → 1 = avisou baixa, 2 = avisou acabando

        /// <summary>(controle, "15%" ou "baixa")</summary>
        public static event Action<string, string> Fraca;

        public static void Iniciar() => _timer ??= new Timer(_ => Conferir(), null, 20000, Timeout.Infinite);

        static void Conferir()
        {
            try
            {
                bool teste = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GMH_EXTRAS_TESTE"));
                if (!ConfigService.Atual.AvisarBateria || (SystemService.Bloqueado() && !teste) || !(teste || App.Controle?.Conectado == true)) return;
                foreach (var b in ControlesExtras.Baterias(ControlesExtras.Procurar()))
                {
                    int nivel = b.Carregando ? 0 : b.Porcento >= 0 ? (b.Porcento <= Acabando ? 2 : b.Porcento <= Baixa ? 1 : 0) : b.Texto == "acabando" ? 2 : b.Texto == "baixa" ? 1 : 0;
                    int antes = _avisado.TryGetValue(b.Nome, out var a) ? a : 0;
                    // só esquece o aviso quando carregou de verdade: a leitura oscila perto do limite
                    if (nivel == 0) { if (b.Carregando || b.Porcento < 0 || b.Porcento > Baixa + 10) _avisado.Remove(b.Nome); continue; }
                    if (nivel <= antes) continue;
                    _avisado[b.Nome] = nivel;
                    var quanto = b.Porcento >= 0 ? b.Porcento + "%" : nivel == 2 ? "quase no fim" : "baixa";
                    Log.Info($"Bateria: {b.Nome}: {quanto}");
                    ToastWindow.Mostrar(nivel == 2 ? "O controle vai desligar logo" : "Bateria do controle baixa", $"{b.Nome}: {quanto}. Ligue no cabo quando puder.", "🔋");
                    Fraca?.Invoke(b.Nome, quanto);
                }
            }
            catch (Exception ex) { Log.Warn("Bateria: " + ex.Message); }
            finally { _timer?.Change(TimeSpan.FromMinutes(5), Timeout.InfiniteTimeSpan); }
        }
    }
}
