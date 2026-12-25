// ======================================================================================================
//  ARQUIVO: Views/SonecaWindow.cs
//  Tela preta da SONECA (3.4.49): cobre todos os monitores enquanto o jogo esta congelado. O texto e fraco e muda de lugar para nao marcar a TV. Clique, Enter, Espaco ou Esc continuam o jogo; o A do controle e lido em SegundaTelaService.Soneca.
//  Nao desliga a TV de verdade: isso faria o Windows trocar as telas de lugar.
// ======================================================================================================
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using GameModeOn.Core;
using GameModeOn.Services;

namespace GameModeOn.Views
{
    public sealed class SonecaWindow : JanelaPorCima
    {
        readonly Action _acordar; readonly StackPanel _texto; readonly DispatcherTimer _muda = new() { Interval = TimeSpan.FromSeconds(25) };
        readonly Random _sorte = new(); bool _fim;

        public SonecaWindow(string jogo, Action acordar) : base(false, true)
        {
            Title = "Soneca"; Background = Brushes.Black; Cursor = Cursors.None; _acordar = acordar;
            _texto = new StackPanel { Opacity = 0.42, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            _texto.Children.Add(new TextBlock { Text = "💤  Soneca", FontSize = 34, FontWeight = FontWeights.SemiBold });
            if (!string.IsNullOrWhiteSpace(jogo)) _texto.Children.Add(new TextBlock { Text = jogo, FontSize = 20, Margin = new Thickness(0, 6, 0, 0) });
            _texto.Children.Add(new TextBlock { Text = AtalhosControle.Rotular("Aperte {A} no controle ou toque em Continuar no celular"), FontSize = 18, Margin = new Thickness(0, 6, 0, 0) });
            var g = new Grid(); g.Children.Add(_texto); Content = g;
            _muda.Tick += (s, e) => { Posicionar(); Mudar(); };
            Loaded += (s, e) => Mudar();
            MouseDown += (s, e) => _acordar();
            PreviewKeyDown += (s, e) => { if (e.Key is Key.Enter or Key.Space or Key.Escape) { e.Handled = true; _acordar(); } };
            Closing += (s, e) => { if (!_fim) { e.Cancel = true; _acordar(); } };   // Alt+F4 = continuar
            Closed += (s, e) => _muda.Stop();
        }

        /// <summary>Sorteia um lugar dentro do monitor principal.</summary>
        void Mudar()
        {
            var todas = System.Windows.Forms.SystemInformation.VirtualScreen; var p = System.Windows.Forms.Screen.PrimaryScreen?.Bounds ?? todas;
            double escala = VisualTreeHelper.GetDpi(this).DpiScaleX;
            double sobraX = Math.Max(0, p.Width / escala - _texto.ActualWidth - 120), sobraY = Math.Max(0, p.Height / escala - _texto.ActualHeight - 120);
            _texto.Margin = new Thickness((p.X - todas.X) / escala + 60 + _sorte.NextDouble() * sobraX, (p.Y - todas.Y) / escala + 60 + _sorte.NextDouble() * sobraY, 0, 0);
        }

        public void Abrir()
        {
            Aparecer(250); _muda.Start();
            Native.SetForegroundWindow(new WindowInteropHelper(this).Handle); Activate(); Focus();
        }

        public void Encerrar() { _fim = true; _muda.Stop(); Sumir(250); }
    }
}
