// ======================================================================================================
//  ARQUIVO: Views/VoltarWindow.cs
//  Pergunta pequena no canto (3.4.49): "O controle esta desligado. Voltar ao desktop?". Nao rouba o foco e some sozinha em 45 s SEM fazer nada. Quem usa: ConviteService.
// ======================================================================================================
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using GameModeOn.Core;
using GameModeOn.Services;

namespace GameModeOn.Views
{
    public sealed class VoltarWindow : Window
    {
        static VoltarWindow _atual;
        readonly DispatcherTimer _fim = new() { Interval = TimeSpan.FromSeconds(45) };

        public static void Perguntar(string modo) => Application.Current?.Dispatcher.BeginInvoke(new Action(() => { _atual?.Close(); _atual = new VoltarWindow(modo); _atual.Show(); }));
        public static void Fechar() => Application.Current?.Dispatcher.BeginInvoke(new Action(() => _atual?.Close()));

        VoltarWindow(string modo)
        {
            Title = "Voltar ao desktop?"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false; Topmost = true; ShowActivated = false; SizeToContent = SizeToContent.WidthAndHeight;
            SetResourceReference(ForegroundProperty, "TextBrush"); SetResourceReference(FontFamilyProperty, "UiFont");
            var p = new StackPanel { MaxWidth = 380 };
            p.Children.Add(Peca.Forte("Terminou de jogar?"));
            p.Children.Add(Peca.Sub($"O controle está desligado há alguns minutos e o modo “{modo}” continua ativo.", new Thickness(0, 6, 0, 12)));
            var b = new StackPanel { Orientation = Orientation.Horizontal };
            b.Children.Add(Peca.Botao("↩  Voltar ao desktop", "BtnPrimario", () => { Close(); Task.Run(() => ModeService.Restaurar()); }));
            b.Children.Add(Peca.Botao("Continuar assim", "BtnSecundario", Close));
            p.Children.Add(b);
            var c = new Border { Child = p, CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(1), Padding = new Thickness(20, 16, 14, 12), Margin = new Thickness(18) };
            c.SetResourceReference(Border.BackgroundProperty, "ToastBrush"); c.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
            Content = c;
            SourceInitialized += (s, e) => { var h = new WindowInteropHelper(this).Handle; Native.SetWindowLong(h, Native.GWL_EXSTYLE, Native.GetWindowLong(h, Native.GWL_EXSTYLE) | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW); };
            Loaded += (s, e) => { var a = SystemParameters.WorkArea; Left = a.Right - ActualWidth; Top = a.Bottom - ActualHeight; };
            _fim.Tick += (s, e) => Close(); _fim.Start();
            Closed += (s, e) => { _fim.Stop(); if (ReferenceEquals(_atual, this)) _atual = null; };
        }
    }
}
