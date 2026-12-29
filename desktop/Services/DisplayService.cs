// ======================================================================================================
//  ARQUIVO: Services/DisplayService.cs
//  Telas/monitores: listar (TelaInfo), capturar e aplicar layouts, modo de tela (so uma, duplicar...), acender todas, e HDR por tela (DefinirHdr). Usa a API de configuracao de display do Windows (SetDisplayConfig).
// ======================================================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using GameModeOn.Core;

namespace GameModeOn.Services
{
    public class TelaInfo
    {
        public string Path { get; set; } = "";       // monitorDevicePath: identifica a tela de forma estável
        public string Nome { get; set; } = "";
        public bool Ativa { get; set; }
        public bool Principal { get; set; }
        public bool HdrSuportado { get; set; }
        public bool HdrLigado { get; set; }
        internal long AdapterLow; internal int AdapterHigh; internal uint TargetId;
        public override string ToString() => Nome + (Ativa ? " (acesa)" : " (apagada)");
    }

    /// <summary>
    /// Escolhe EXATAMENTE quais telas ficam acesas (resolve o bug de 2 monitores + 1 TV).
    /// Usa a API CCD do Windows (SetDisplayConfig) e identifica cada tela pelo caminho estável do monitor,
    /// não por número (que muda quando o Windows reordena).
    /// </summary>
    public static class DisplayService
    {
        #region interop
        [StructLayout(LayoutKind.Sequential)] struct LUID { public uint Low; public int High; }
        [StructLayout(LayoutKind.Sequential)] struct RATIONAL { public uint Num, Den; }

        [StructLayout(LayoutKind.Sequential)]
        struct PATH_SOURCE { public LUID adapterId; public uint id; public uint modeInfoIdx; public uint statusFlags; }

        [StructLayout(LayoutKind.Sequential)]
        struct PATH_TARGET
        {
            public LUID adapterId; public uint id; public uint modeInfoIdx;
            public uint outputTechnology; public uint rotation; public uint scaling;
            public RATIONAL refreshRate; public uint scanLineOrdering;
            public int targetAvailable; public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct PATH_INFO { public PATH_SOURCE sourceInfo; public PATH_TARGET targetInfo; public uint flags; }

        [StructLayout(LayoutKind.Explicit, Size = 64)]
        struct MODE_INFO
        {
            [FieldOffset(0)] public uint infoType;
            [FieldOffset(4)] public uint id;
            [FieldOffset(8)] public LUID adapterId;
            [FieldOffset(16)] public long u0; [FieldOffset(24)] public long u1; [FieldOffset(32)] public long u2;
            [FieldOffset(40)] public long u3; [FieldOffset(48)] public long u4; [FieldOffset(56)] public long u5;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct HEADER { public uint type; public uint size; public LUID adapterId; public uint id; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct TARGET_NAME
        {
            public HEADER header; public uint flags; public uint outputTechnology;
            public ushort edidManufactureId; public ushort edidProductCodeId; public uint connectorInstance;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string monitorFriendlyDeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string monitorDevicePath;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct ADV_COLOR_INFO { public HEADER header; public uint value; public uint colorEncoding; public uint bitsPerColorChannel; }

        [StructLayout(LayoutKind.Sequential)]
        struct ADV_COLOR_SET { public HEADER header; public uint enable; }

        [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes);
        [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint flags, ref uint pathCount, [Out] PATH_INFO[] paths, ref uint modeCount, [Out] MODE_INFO[] modes, IntPtr topology);
        [DllImport("user32.dll")] static extern int SetDisplayConfig(uint pathCount, [In] PATH_INFO[] paths, uint modeCount, [In] MODE_INFO[] modes, uint flags);
        [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo(ref TARGET_NAME info);
        [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo(ref ADV_COLOR_INFO info);
        [DllImport("user32.dll")] static extern int DisplayConfigSetDeviceInfo(ref ADV_COLOR_SET info);

        const uint QDC_ALL_PATHS = 1, QDC_ONLY_ACTIVE = 2;
        const uint SDC_TOPOLOGY_SUPPLIED = 0x10, SDC_USE_SUPPLIED = 0x20, SDC_VALIDATE = 0x40, SDC_APPLY = 0x80,
                   SDC_SAVE_TO_DB = 0x200, SDC_ALLOW_CHANGES = 0x400, SDC_ALLOW_PATH_ORDER = 0x2000;
        const uint PATH_ACTIVE = 1;
        const uint IDX_INVALID = 0xFFFFFFFF;
        #endregion

        private static readonly object _lock = new object();

        private static bool Consulta(uint flags, out PATH_INFO[] paths, out MODE_INFO[] modes)
        {
            paths = Array.Empty<PATH_INFO>(); modes = Array.Empty<MODE_INFO>();
            for (int tentativa = 0; tentativa < 3; tentativa++)
            {
                if (GetDisplayConfigBufferSizes(flags, out uint pc, out uint mc) != 0) return false;
                var p = new PATH_INFO[pc]; var m = new MODE_INFO[mc];
                int r = QueryDisplayConfig(flags, ref pc, p, ref mc, m, IntPtr.Zero);
                if (r == 122) continue; // ERROR_INSUFFICIENT_BUFFER: tenta de novo
                if (r != 0) return false;
                paths = p.Take((int)pc).ToArray(); modes = m.Take((int)mc).ToArray();
                return true;
            }
            return false;
        }

        private static (string nome, string path) NomeDoAlvo(PATH_TARGET t)
        {
            var n = new TARGET_NAME();
            n.header.type = 2; // GET_TARGET_NAME
            n.header.size = (uint)Marshal.SizeOf<TARGET_NAME>();
            n.header.adapterId = t.adapterId; n.header.id = t.id;
            if (DisplayConfigGetDeviceInfo(ref n) != 0) return (null, null);
            var nome = string.IsNullOrWhiteSpace(n.monitorFriendlyDeviceName) ? "Tela " + t.id : n.monitorFriendlyDeviceName;
            return (nome, n.monitorDevicePath);
        }

        /// <summary>Lista todas as telas físicas conectadas (acesas ou apagadas).</summary>
        public static List<TelaInfo> Listar()
        {
            lock (_lock)
            {
                var res = new Dictionary<string, TelaInfo>();
                if (!Consulta(QDC_ALL_PATHS, out var all, out _)) return new List<TelaInfo>();
                Consulta(QDC_ONLY_ACTIVE, out var ativos, out var modosAtivos);

                foreach (var p in all)
                {
                    if (p.targetInfo.targetAvailable == 0) continue;
                    var (nome, path) = NomeDoAlvo(p.targetInfo);
                    if (string.IsNullOrEmpty(path)) continue;

                    var ativo = ativos.FirstOrDefault(a => a.targetInfo.id == p.targetInfo.id &&
                        a.targetInfo.adapterId.Low == p.targetInfo.adapterId.Low && a.targetInfo.adapterId.High == p.targetInfo.adapterId.High);
                    bool isAtiva = ativos.Any(a => a.targetInfo.id == p.targetInfo.id &&
                        a.targetInfo.adapterId.Low == p.targetInfo.adapterId.Low && a.targetInfo.adapterId.High == p.targetInfo.adapterId.High);

                    if (!res.TryGetValue(path, out var info))
                    {
                        info = new TelaInfo { Path = path, Nome = nome, AdapterLow = p.targetInfo.adapterId.Low, AdapterHigh = p.targetInfo.adapterId.High, TargetId = p.targetInfo.id };
                        res[path] = info;
                    }
                    if (isAtiva) info.Ativa = true;

                    if (isAtiva)
                    {
                        // principal = fonte posicionada em (0,0)
                        int idx = (int)ativo.sourceInfo.modeInfoIdx;
                        if (idx >= 0 && idx < modosAtivos.Length && modosAtivos[idx].infoType == 1)
                        {
                            // SOURCE mode: width(4) height(4) pixelFormat(4) posX(4) posY(4) -> u0 = w|h<<32, u1 = fmt|posX<<32, u2 = posY
                            int posX = (int)(modosAtivos[idx].u1 >> 32);
                            int posY = (int)(modosAtivos[idx].u2 & 0xFFFFFFFF);
                            if (posX == 0 && posY == 0) info.Principal = true;
                        }
                        try
                        {
                            var h = LerHdr(info);
                            info.HdrSuportado = h.sup; info.HdrLigado = h.on;
                        }
                        catch { }
                    }
                }
                return res.Values.OrderByDescending(t => t.Ativa).ThenBy(t => t.Nome).ToList();
            }
        }

        /// <summary>Guarda o layout atual (quais telas estão acesas) para usar depois num modo.</summary>
        public static LayoutTelas CapturarAtual(string nome)
        {
            var ativas = Listar().Where(t => t.Ativa).ToList();
            return new LayoutTelas
            {
                Nome = nome,
                TelasAtivas = ativas.Select(t => t.Path).ToList(),
                NomesAtivos = ativas.Select(t => t.Nome).ToList(),
                PrincipalPath = ativas.FirstOrDefault(t => t.Principal)?.Path ?? ativas.FirstOrDefault()?.Path ?? ""
            };
        }

        /// <summary>
        /// Aplica o valor do campo "Tela" de um modo. Retorna (ok, mensagem).
        /// manter | internal | external | extend | clone | layout:&lt;id&gt;
        /// </summary>
        public static (bool ok, string msg) AplicarModo(string tela)
        {
            if (string.IsNullOrEmpty(tela) || tela == "manter") return (true, "Telas mantidas");
            if (tela.StartsWith("layout:", StringComparison.OrdinalIgnoreCase))
            {
                var id = tela.Substring(7);
                var lay = ConfigService.Layouts.FirstOrDefault(l => l.Id == id);
                if (lay == null) return (false, "Layout de telas não encontrado — abra o modo e escolha as telas.");
                return AplicarLayout(lay);
            }
            // topologias simples do Windows (não escolhem tela específica)
            string arg = tela switch { "internal" => "/internal", "external" => "/external", "extend" => "/extend", "clone" => "/clone", _ => null };
            if (arg == null) return (false, "Opção de tela desconhecida: " + tela);
            try
            {
                using var p = Process.Start(new ProcessStartInfo("DisplaySwitch.exe", arg) { UseShellExecute = false, CreateNoWindow = true });
                p?.WaitForExit(5000);
                return (true, "Telas: " + tela);
            }
            catch (Exception ex) { Log.Error("DisplaySwitch falhou", ex); return (false, ex.Message); }
        }

        // ---------- 3.4.50: reconhecer a tela mesmo quando ela muda de código ----------
        /// <summary>
        /// Separa o caminho da tela em fabricante+modelo ("SAM7557") e conector ("UID4352").
        /// TVs mudam o modelo sozinhas (ex.: ao ligar o Modo Jogo ou o HDR): SAM7557 vira SAM755C na mesma entrada.
        /// </summary>
        private static (string fabricante, string conector) Partes(string path)
        {
            var p = (path ?? "").Split('#');
            if (p.Length < 3) return ("", "");
            int u = p[2].LastIndexOf("UID", StringComparison.OrdinalIgnoreCase);
            return (p[1].Length >= 3 ? p[1].Substring(0, 3).ToUpperInvariant() : "", u >= 0 ? p[2].Substring(u).ToUpperInvariant() : "");
        }

        private static bool MesmaEntrada(string a, string b)
        {
            var x = Partes(a); var y = Partes(b);
            return x.fabricante != "" && x.conector != "" && x == y;
        }

        /// <summary>
        /// Acha, entre as telas conectadas, a que corresponde a cada caminho guardado (null = não está conectada).
        /// Ordem: caminho igual; mesmo fabricante no mesmo conector; mesmo fabricante e nome em outro conector (só se não houver dúvida).
        /// </summary>
        public static TelaInfo[] Reconhecer(IList<string> paths, IList<string> nomes, List<TelaInfo> telas)
        {
            var res = new TelaInfo[paths.Count];
            for (int i = 0; i < paths.Count; i++)
                res[i] = telas.FirstOrDefault(t => !res.Contains(t) && string.Equals(t.Path, paths[i], StringComparison.OrdinalIgnoreCase));
            for (int i = 0; i < paths.Count; i++)
                res[i] ??= telas.FirstOrDefault(t => !res.Contains(t) && MesmaEntrada(t.Path, paths[i]));
            for (int i = 0; i < paths.Count; i++)
            {
                var nome = nomes != null && i < nomes.Count ? nomes[i] : "";
                if (res[i] != null || string.IsNullOrEmpty(nome)) continue;
                // entrada repetida (a mesma tela guardada com os dois códigos): não é outra tela
                if (res.Any(r => r != null && MesmaEntrada(r.Path, paths[i]))) continue;
                var iguais = telas.Where(t => t.Nome == nome && Partes(t.Path).fabricante == Partes(paths[i]).fabricante).ToList();
                if (iguais.Count == 1 && !res.Contains(iguais[0])) res[i] = iguais[0];
            }
            return res;
        }

        /// <summary>Caminho atual de uma tela guardada; o próprio caminho se ela não está conectada.</summary>
        public static string CaminhoAtual(string path, List<TelaInfo> telas = null) =>
            string.IsNullOrEmpty(path) ? "" : Reconhecer(new[] { path }, null, telas ?? Listar())[0]?.Path ?? path;

        /// <summary>As telas guardadas são exatamente as que estão acesas agora?</summary>
        public static bool SaoAsAcesas(IList<string> paths)
        {
            var ativas = Listar().Where(t => t.Ativa).ToList();
            return paths.Count == ativas.Count && Reconhecer(paths, null, ativas).All(t => t != null);
        }

        /// <summary>Troca, num layout guardado, os códigos velhos pelos atuais (para as telas de ajuste mostrarem a escolha certa).</summary>
        public static void AtualizarCodigos(LayoutTelas lay, List<TelaInfo> telas)
        {
            if (lay == null || telas.Count == 0) return;
            var achadas = Reconhecer(lay.TelasAtivas, lay.NomesAtivos, telas);
            var paths = new List<string>(); var nomes = new List<string>();
            for (int i = 0; i < achadas.Length; i++)
            {
                var velho = lay.TelasAtivas[i];
                if (achadas[i] == null && achadas.Any(a => a != null && MesmaEntrada(a.Path, velho))) continue;   // repetida
                paths.Add(achadas[i]?.Path ?? velho);
                nomes.Add(achadas[i]?.Nome ?? (i < lay.NomesAtivos.Count ? lay.NomesAtivos[i] : "Tela"));
                if (string.Equals(lay.PrincipalPath, velho, StringComparison.OrdinalIgnoreCase)) lay.PrincipalPath = paths[^1];
            }
            lay.TelasAtivas = paths; lay.NomesAtivos = nomes;
        }

        private static List<TelaInfo> Desejadas(LayoutTelas lay) =>
            Reconhecer(lay.TelasAtivas, lay.NomesAtivos, Listar()).Where(t => t != null).ToList();

        /// <summary>Monta 1 caminho por tela, sem repetir a "fonte" (saída da placa). null = não deu; a tela vem em 'faltou'.</summary>
        private static PATH_INFO[] MontarCaminhos(List<TelaInfo> desejadas, out string faltou)
        {
            faltou = "";
            if (!Consulta(QDC_ALL_PATHS, out var all, out _)) { faltou = "todas"; return null; }
            var escolhidos = new List<PATH_INFO>();
            var fontesUsadas = new HashSet<(long, uint)>();
            foreach (var t in desejadas)
            {
                bool achou = false;
                foreach (var c in all.Where(p => p.targetInfo.targetAvailable != 0 && p.targetInfo.id == t.TargetId &&
                             p.targetInfo.adapterId.Low == (uint)t.AdapterLow && p.targetInfo.adapterId.High == t.AdapterHigh)
                         .OrderByDescending(p => (p.flags & PATH_ACTIVE) != 0))
                {
                    if (!fontesUsadas.Add((((long)c.sourceInfo.adapterId.High << 32) | c.sourceInfo.adapterId.Low, c.sourceInfo.id))) continue;
                    var p = c;
                    p.flags |= PATH_ACTIVE;
                    p.sourceInfo.modeInfoIdx = IDX_INVALID;
                    p.targetInfo.modeInfoIdx = IDX_INVALID;
                    escolhidos.Add(p); achou = true; break;
                }
                if (!achou) { faltou = t.Nome; return null; }
            }
            return escolhidos.ToArray();
        }

        // As duas formas de pedir a troca, na ordem em que são tentadas.
        // CORREÇÃO 3.4.50: "salvar" (SAVE_TO_DB) só existe junto com USE_SUPPLIED. Pedir junto com a topologia dava
        // sempre erro 87, e a troca por telas escolhidas era desfeita.
        private static readonly (string nome, uint flags)[] Formas =
        {
            ("lembrada pelo Windows", SDC_TOPOLOGY_SUPPLIED | SDC_ALLOW_PATH_ORDER),   // mantém posição, resolução e Hz de antes
            ("nova", SDC_USE_SUPPLIED | SDC_ALLOW_CHANGES | SDC_SAVE_TO_DB)             // combinação que o Windows ainda não conhece
        };

        /// <summary>Pergunta ao Windows se aceitaria o layout, sem mudar nada. Um código por forma (0 = aceita).</summary>
        public static (List<string> telas, int[] codigos) ValidarLayout(LayoutTelas layout)
        {
            lock (_lock)
            {
                var d = Desejadas(layout);
                var arr = d.Count == 0 ? null : MontarCaminhos(d, out _);
                return (d.Select(t => t.Nome).ToList(), arr == null ? Array.Empty<int>()
                    : Formas.Select(f => SetDisplayConfig((uint)arr.Length, arr, 0, null, SDC_VALIDATE | f.flags)).ToArray());
            }
        }

        /// <summary>Deixa acesas só as telas do layout; apaga as demais. Valida antes e desfaz se falhar.</summary>
        public static (bool ok, string msg) AplicarLayout(LayoutTelas layout)
        {
            var r = AplicarLayoutInterno(layout);
            if (r.ok) Log.Info($"Telas ({layout?.Nome}): {r.msg}"); else Log.Warn($"Telas ({layout?.Nome}): {r.msg}");
            return r;
        }

        private static (bool ok, string msg) AplicarLayoutInterno(LayoutTelas layout)
        {
            if (layout == null || layout.TelasAtivas.Count == 0) return (false, "Layout sem telas.");

            // a TV pode estar acordando: espera até 3 s ela aparecer (fora da trava, para não segurar a janela do app)
            for (int i = 0; i < 6; i++)
            {
                var achadas = Reconhecer(layout.TelasAtivas, layout.NomesAtivos, Listar());
                if (achadas.All(t => t != null)) break;
                System.Threading.Thread.Sleep(500);
            }

            lock (_lock)
            {
                var desejadas = Desejadas(layout);
                if (desejadas.Count == 0)
                    return (false, "Nenhuma das telas deste modo está conectada agora (TV desligada ou cabo solto?). Nada foi alterado.");
                var acesasAntes = Listar().Where(t => t.Ativa).Select(t => t.Path).ToList();
                if (!Consulta(QDC_ONLY_ACTIVE, out var backupPaths, out var backupModes))
                    return (false, "Não consegui ler a configuração atual das telas.");

                int codigo = 0; bool mexeu = false;
                foreach (var forma in Formas)
                {
                    // refeito a cada tentativa: a troca anterior pode ter mudado os códigos das telas
                    desejadas = Desejadas(layout);
                    if (desejadas.Count == 0) break;
                    var arr = MontarCaminhos(desejadas, out var faltou);
                    if (arr == null) return (false, $"Não achei uma saída livre para '{faltou}'.");

                    int v = SetDisplayConfig((uint)arr.Length, arr, 0, null, SDC_VALIDATE | forma.flags);
                    if (v != 0) { codigo = v; continue; }
                    int r = SetDisplayConfig((uint)arr.Length, arr, 0, null, SDC_APPLY | forma.flags);
                    if (r != 0) { codigo = r; Log.Warn($"Troca de telas, forma {forma.nome}: código {r}"); continue; }
                    mexeu = true;

                    // confere: TVs demoram a "acordar" e podem voltar com outro código, por isso reconhece de novo a cada vez
                    for (int tentativa = 0; tentativa < 10; tentativa++)
                    {
                        System.Threading.Thread.Sleep(500);
                        desejadas = Desejadas(layout);
                        if (desejadas.Count > 0 && desejadas.All(d => d.Ativa) && Listar().Count(t => t.Ativa) == desejadas.Count)
                        {
                            var msg = "Telas: " + string.Join(" + ", desejadas.Select(d => d.Nome));
                            int fora = layout.TelasAtivas.Count - desejadas.Count;
                            return (true, fora > 0 ? msg + $" ({fora} não encontrada{(fora > 1 ? "s" : "")}: desligada?)" : msg);
                        }
                    }
                    Log.Warn($"Troca de telas, forma {forma.nome}: o Windows aceitou, mas ficaram acesas {string.Join(" + ", Listar().Where(t => t.Ativa).Select(t => t.Nome))}");
                }

                if (mexeu && !SaoAsAcesas(acesasAntes)) Reverter(backupPaths, backupModes);
                return (false, codigo != 0 && !mexeu ? $"O Windows recusou essa troca de telas (código {codigo}). Nada foi alterado."
                    : "A tela pedida não acendeu. Voltei as telas como estavam.");
            }
        }

        // ---------- 3.4.33: usados pelo addon "GamePad do Cemu" ----------
        private static bool ModoDaTela(string path, PATH_INFO[] paths, MODE_INFO[] modos, out int idx)
        {
            idx = -1;
            foreach (var p in paths)
            {
                if (!string.Equals(NomeDoAlvo(p.targetInfo).path, path, StringComparison.OrdinalIgnoreCase)) continue;
                int i = (int)p.sourceInfo.modeInfoIdx;
                if (i < 0 || i >= modos.Length || modos[i].infoType != 1) return false;
                idx = i; return true;
            }
            return false;
        }

        /// <summary>Posição e tamanho (em pixels) de uma tela acesa. null = apagada ou desconectada.</summary>
        public static (int x, int y, int w, int h)? Retangulo(string path)
        {
            lock (_lock)
            {
                if (!Consulta(QDC_ONLY_ACTIVE, out var paths, out var modos) || !ModoDaTela(path, paths, modos, out int i)) return null;
                return ((int)(modos[i].u1 >> 32), (int)(modos[i].u2 & 0xFFFFFFFF), (int)(modos[i].u0 & 0xFFFFFFFF), (int)(modos[i].u0 >> 32));
            }
        }

        /// <summary>Faz esta tela ser a principal (posição 0,0) sem apagar nem acender nenhuma.</summary>
        public static bool TornarPrincipal(string path, bool soValidar = false)
        {
            lock (_lock)
            {
                if (!Consulta(QDC_ONLY_ACTIVE, out var paths, out var modos) || !ModoDaTela(path, paths, modos, out int alvo)) return false;
                int dx = (int)(modos[alvo].u1 >> 32), dy = (int)(modos[alvo].u2 & 0xFFFFFFFF);
                if (dx == 0 && dy == 0) return true;
                for (int i = 0; i < modos.Length; i++)
                {
                    if (modos[i].infoType != 1) continue;
                    int x = (int)(modos[i].u1 >> 32) - dx, y = (int)(modos[i].u2 & 0xFFFFFFFF) - dy;
                    modos[i].u1 = (modos[i].u1 & 0xFFFFFFFFL) | ((long)x << 32);
                    modos[i].u2 = (modos[i].u2 & unchecked((long)0xFFFFFFFF00000000)) | (uint)y;
                }
                int r = SetDisplayConfig((uint)paths.Length, paths, (uint)modos.Length, modos,
                    (soValidar ? SDC_VALIDATE : SDC_APPLY | SDC_SAVE_TO_DB) | SDC_USE_SUPPLIED | SDC_ALLOW_CHANGES);
                if (r != 0) Log.Warn("Trocar a tela principal: código " + r);
                return r == 0;
            }
        }

        /// <summary>Botão de pânico: acende todas as telas conectadas (estender).</summary>
        public static (bool ok, string msg) AcenderTodas()
        {
            var lay = new LayoutTelas { Nome = "Todas", TelasAtivas = Listar().Select(t => t.Path).ToList() };
            if (lay.TelasAtivas.Count == 0) return (false, "Nenhuma tela encontrada.");
            var r = AplicarLayout(lay);
            if (!r.ok) return AplicarModo("extend");
            return r;
        }

        private static void Reverter(PATH_INFO[] paths, MODE_INFO[] modes)
        {
            try
            {
                int r = SetDisplayConfig((uint)paths.Length, paths, (uint)modes.Length, modes, SDC_APPLY | SDC_USE_SUPPLIED | SDC_ALLOW_CHANGES | SDC_SAVE_TO_DB);
                if (r != 0) { Log.Error("Reverter falhou: " + r); AplicarModo("extend"); }
            }
            catch (Exception ex) { Log.Error("Reverter exceção", ex); }
        }

        #region HDR
        private static (bool sup, bool on) LerHdr(TelaInfo t)
        {
            var i = new ADV_COLOR_INFO();
            i.header.type = 9; // GET_ADVANCED_COLOR_INFO
            i.header.size = (uint)Marshal.SizeOf<ADV_COLOR_INFO>();
            i.header.adapterId = new LUID { Low = (uint)t.AdapterLow, High = t.AdapterHigh };
            i.header.id = t.TargetId;
            if (DisplayConfigGetDeviceInfo(ref i) != 0) return (false, false);
            return ((i.value & 1) != 0, (i.value & 2) != 0);
        }

        /// <summary>Liga/desliga o HDR de uma tela. Retorna false se a tela não suporta.</summary>
        public static bool DefinirHdr(string telaPath, bool ligar)
        {
            lock (_lock)
            {
                var t = Listar().FirstOrDefault(x => string.Equals(x.Path, telaPath, StringComparison.OrdinalIgnoreCase));
                if (t == null || !t.HdrSuportado) return false;
                if (t.HdrLigado == ligar) return true;
                var s = new ADV_COLOR_SET();
                s.header.type = 10; // SET_ADVANCED_COLOR_STATE
                s.header.size = (uint)Marshal.SizeOf<ADV_COLOR_SET>();
                s.header.adapterId = new LUID { Low = (uint)t.AdapterLow, High = t.AdapterHigh };
                s.header.id = t.TargetId;
                s.enable = ligar ? 1u : 0u;
                return DisplayConfigSetDeviceInfo(ref s) == 0;
            }
        }

        /// <summary>HDR em todas as telas acesas que suportam (usado pelo checkbox HDR do modo).</summary>
        public static int DefinirHdrNasAtivas(bool ligar)
        {
            int n = 0;
            foreach (var t in Listar().Where(x => x.Ativa && x.HdrSuportado))
                if (DefinirHdr(t.Path, ligar)) n++;
            return n;
        }

        public static bool AlgumaAtivaSuportaHdr() => Listar().Any(x => x.Ativa && x.HdrSuportado);
        #endregion
    }
}
