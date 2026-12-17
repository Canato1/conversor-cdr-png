using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using ImageMagick;
using VGCoreInterop;

[assembly: AssemblyTitle("Conversor de Imagens para PNG")]
[assembly: AssemblyProduct("Conversor de Imagens para PNG - LC Confeccoes")]
[assembly: AssemblyCompany("Enrique Canato")]
[assembly: AssemblyCopyright("Desenvolvido por Enrique Canato")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]

namespace ConversorCDR
{
    public class MainForm : Form
    {
        // Mesmo limite usado no servidor (ver IMAGEM_MAX_PX em
        // app/api/marcas/[id]/estampas-upload/route.ts) — convertendo já no
        // tamanho certo aqui, o upload não precisa mais processar arquivo
        // grande nenhum.
        private const int TAMANHO_SITE_PX = 600;

        private TextBox log;
        private ProgressBar progress;
        private Label labelProgresso;
        private Button btnIniciar;
        private Button btnCancelar;
        private volatile bool cancelado;
        private RadioButton rbQualidadeMaxima;
        private RadioButton rbTamanhoSite;
        private RadioButton rbSomenteTiff;
        private RadioButton rbSomenteCdr;

        public MainForm()
        {
            Text = "Conversor de Imagens para PNG - Desenvolvido por Enrique Canato";
            Width = 640;
            Height = 510;
            StartPosition = FormStartPosition.CenterScreen;

            log = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Dock = DockStyle.Fill,
                Font = new System.Drawing.Font("Consolas", 9)
            };
            labelProgresso = new Label
            {
                Text = "",
                Dock = DockStyle.Bottom,
                Height = 20,
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            };
            progress = new ProgressBar { Dock = DockStyle.Bottom, Height = 24 };
            btnIniciar = new Button { Text = "Selecionar pastas e converter", Width = 480, Height = 40 };
            btnIniciar.Click += BtnIniciar_Click;
            btnCancelar = new Button { Text = "Cancelar", Width = 100, Height = 40, Enabled = false, Margin = new Padding(8, 0, 0, 0) };
            btnCancelar.Click += (s, e) =>
            {
                cancelado = true;
                btnCancelar.Enabled = false;
                Log("Cancelando... para depois de terminar o arquivo atual.");
            };
            var painelBotoes = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                FlowDirection = FlowDirection.LeftToRight
            };
            painelBotoes.Controls.Add(btnIniciar);
            painelBotoes.Controls.Add(btnCancelar);

            var rodape = new Label
            {
                Text = "Desenvolvido por Enrique Canato",
                Dock = DockStyle.Bottom,
                Height = 20,
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter,
                Font = new System.Drawing.Font("Segoe UI", 8, System.Drawing.FontStyle.Italic),
                ForeColor = System.Drawing.Color.DimGray
            };

            var instrucoes = new Label
            {
                Text = "Escolha o que converter e a qualidade, depois clique no botao abaixo: primeiro selecione a "
                     + "pasta com os arquivos, em seguida a pasta de destino onde os .png convertidos serao salvos.",
                Dock = DockStyle.Top,
                Height = 44,
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter,
                Padding = new Padding(10, 0, 10, 0)
            };

            // Separado assim porque o CDR precisa abrir o CorelDRAW (via
            // automacao) para converter, o que disputa a mesma instancia que
            // o desenhista pode estar usando ao vivo — "somente TIFF" deixa
            // rodar em paralelo sem incomodar, "somente CDR" fica pra rodar
            // sozinho (ex.: fim de expediente).
            rbSomenteTiff = new RadioButton
            {
                Text = "Somente TIFF/TIFF (não abre o CorelDRAW — pode rodar com o desenhista trabalhando)",
                Checked = true,
                AutoSize = true
            };
            rbSomenteCdr = new RadioButton
            {
                Text = "Somente CDR (abre o CorelDRAW — rodar sozinho, sem ninguém usando o Corel)",
                AutoSize = true
            };
            var painelTipo = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 50,
                FlowDirection = FlowDirection.TopDown,
                Padding = new Padding(10, 4, 10, 4)
            };
            painelTipo.Controls.Add(rbSomenteTiff);
            painelTipo.Controls.Add(rbSomenteCdr);

            rbQualidadeMaxima = new RadioButton
            {
                Text = "Qualidade máxima (sem redimensionar)",
                Checked = true,
                AutoSize = true
            };
            rbTamanhoSite = new RadioButton
            {
                Text = string.Format("Tamanho do site (redimensiona pra {0}x{0})", TAMANHO_SITE_PX),
                AutoSize = true
            };
            var painelQualidade = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 30,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(10, 4, 10, 4)
            };
            rbTamanhoSite.Margin = new Padding(16, 3, 3, 3);
            painelQualidade.Controls.Add(rbQualidadeMaxima);
            painelQualidade.Controls.Add(rbTamanhoSite);

            Controls.Add(log);
            Controls.Add(labelProgresso);
            Controls.Add(rodape);
            Controls.Add(progress);
            Controls.Add(painelTipo);
            Controls.Add(painelQualidade);
            Controls.Add(painelBotoes);
            Controls.Add(instrucoes);
        }

        private void BtnIniciar_Click(object sender, EventArgs e)
        {
            using (var fbdOrigem = new FolderBrowserDialog { Description = "Selecione a pasta com os arquivos" })
            {
                if (fbdOrigem.ShowDialog() != DialogResult.OK) return;
                using (var fbdDestino = new FolderBrowserDialog { Description = "Selecione a pasta onde salvar os PNG convertidos" })
                {
                    if (fbdDestino.ShowDialog() != DialogResult.OK) return;
                    Converter(fbdOrigem.SelectedPath, fbdDestino.SelectedPath, rbTamanhoSite.Checked, rbSomenteTiff.Checked);
                }
            }
        }

        // AppContext.BaseDirectory funciona tanto no build normal quanto no
        // publish single-file — Assembly.Location sempre retorna vazio
        // nesse último caso, o que quebraria o log na primeira gravação.
        private static readonly string LogFilePath = Path.Combine(AppContext.BaseDirectory, "log.txt");

        private void Log(string msg)
        {
            log.AppendText(msg + Environment.NewLine);
            File.AppendAllText(LogFilePath, msg + Environment.NewLine);
            System.Windows.Forms.Application.DoEvents();
        }

        /// <summary>
        /// Redimensiona preservando a proporção, só encolhendo (nunca amplia)
        /// — mesma regra do `fit: "inside", withoutEnlargement: true` do sharp
        /// usado no servidor.
        /// </summary>
        private static System.Drawing.Bitmap RedimensionarSeNecessario(System.Drawing.Bitmap original, int maxPx)
        {
            if (original.Width <= maxPx && original.Height <= maxPx) return null;

            double escala = Math.Min((double)maxPx / original.Width, (double)maxPx / original.Height);
            int novaLargura = Math.Max(1, (int)Math.Round(original.Width * escala));
            int novaAltura = Math.Max(1, (int)Math.Round(original.Height * escala));

            var redimensionada = new System.Drawing.Bitmap(novaLargura, novaAltura);
            using (var g = Graphics.FromImage(redimensionada))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(original, 0, 0, novaLargura, novaAltura);
            }
            return redimensionada;
        }

        /// <summary>
        /// Reencoda `original` como PNG em `caminhoSaida`, redimensionando
        /// antes se `redimensionarParaSite` estiver marcado. Reabrir e
        /// regravar com o codificador PNG do .NET também reduz bastante o
        /// tamanho do PNG exportado pelo CorelDRAW, sem alterar pixel nenhum
        /// quando não há redimensionamento.
        /// </summary>
        private static void SalvarComoPng(System.Drawing.Bitmap original, string caminhoSaida, bool redimensionarParaSite)
        {
            System.Drawing.Bitmap redimensionada = redimensionarParaSite ? RedimensionarSeNecessario(original, TAMANHO_SITE_PX) : null;
            try
            {
                var final = redimensionada ?? original;
                final.Save(caminhoSaida, ImageFormat.Png);
            }
            finally
            {
                if (redimensionada != null) redimensionada.Dispose();
            }
        }

        /// <summary>
        /// Usa o Magick.NET em vez do GDI+ (<see cref="System.Drawing.Bitmap"/>)
        /// pra ler o TIFF — o GDI+ não decodifica TIFF em CMYK (comum em
        /// arquivo de gráfica/impressão exportado do CorelDRAW), e estoura
        /// "Parâmetro inválido" sem detalhe nenhum. O Magick.NET lê CMYK (com
        /// ou sem canal extra) e converte pra sRGB corretamente antes de
        /// salvar como PNG.
        /// </summary>
        private void ConverterTiff(string caminho, string caminhoSaida, bool redimensionarParaSite)
        {
            using (var imagem = new MagickImage(caminho))
            {
                if (imagem.ColorSpace == ColorSpace.CMYK)
                {
                    imagem.ColorSpace = ColorSpace.sRGB;
                }
                if (redimensionarParaSite)
                {
                    var geometria = new MagickGeometry((uint)TAMANHO_SITE_PX, (uint)TAMANHO_SITE_PX)
                    {
                        // Só encolhe (nunca amplia) — mesma regra do
                        // `RedimensionarSeNecessario` usado no caminho do CDR.
                        Greater = true,
                    };
                    imagem.Resize(geometria);
                }
                imagem.Format = MagickFormat.Png;
                imagem.Write(caminhoSaida);
            }
        }

        private static readonly Dictionary<long, string> COMPRESSOES = new Dictionary<long, string>
        {
            { 1, "sem compressão" }, { 2, "CCITT 1D" }, { 3, "Group 3 Fax" }, { 4, "Group 4 Fax" },
            { 5, "LZW" }, { 6, "JPEG (antigo)" }, { 7, "JPEG" }, { 8, "Deflate/ZIP" }, { 32773, "PackBits" },
        };

        private static readonly Dictionary<long, string> FOTOMETRICOS = new Dictionary<long, string>
        {
            { 0, "escala de cinza (0=branco)" }, { 1, "escala de cinza" }, { 2, "RGB" },
            { 3, "paleta de cores" }, { 4, "máscara" }, { 5, "CMYK" }, { 6, "YCbCr" }, { 8, "CIELab" },
        };

        /// <summary>
        /// Lê os tags básicos do cabeçalho IFD do TIFF (compressão, modo de cor,
        /// bits por amostra) direto dos bytes do arquivo, sem depender do GDI+ —
        /// é exatamente isso que o GDI+ não consegue decodificar (ex.: TIFF em
        /// CMYK, que é comum em arquivo de gráfica/impressão) que faz o
        /// `new Bitmap(...)` falhar com a mensagem genérica "Parâmetro inválido",
        /// sem detalhe nenhum sobre o motivo real.
        /// </summary>
        private static string DescreverTiff(string caminho)
        {
            try
            {
                using (var fs = new FileStream(caminho, FileMode.Open, FileAccess.Read))
                using (var br = new BinaryReader(fs))
                {
                    byte[] bom = br.ReadBytes(2);
                    bool little;
                    if (bom[0] == 0x49 && bom[1] == 0x49) little = true;
                    else if (bom[0] == 0x4D && bom[1] == 0x4D) little = false;
                    else return "cabeçalho TIFF não reconhecido";

                    Func<ushort> lerU16 = () =>
                    {
                        byte[] b = br.ReadBytes(2);
                        return little ? (ushort)(b[0] | (b[1] << 8)) : (ushort)(b[1] | (b[0] << 8));
                    };
                    Func<uint> lerU32 = () =>
                    {
                        byte[] b = br.ReadBytes(4);
                        return little
                            ? (uint)(b[0] | (b[1] << 8) | (b[2] << 16) | (b[3] << 24))
                            : (uint)(b[3] | (b[2] << 8) | (b[1] << 16) | (b[0] << 24));
                    };

                    if (lerU16() != 42) return "número mágico do TIFF incorreto";

                    uint offsetIfd = lerU32();
                    fs.Seek(offsetIfd, SeekOrigin.Begin);
                    ushort numEntradas = lerU16();

                    var tags = new Dictionary<int, long>();
                    for (int i = 0; i < numEntradas; i++)
                    {
                        ushort tag = lerU16();
                        ushort tipo = lerU16();
                        uint count = lerU32();
                        long posValor = fs.Position;

                        // SHORT (2 bytes) ou LONG (4 bytes): só cabe embutido no campo de 4
                        // bytes quando count*tamanho <= 4 — do contrário o campo é, na
                        // verdade, um offset pra outro lugar do arquivo (ex.: BitsPerSample
                        // com mais de uma amostra). Só nos interessa o 1º valor de cada tag.
                        if (tipo == 3) // SHORT
                        {
                            uint tamanho = count * 2;
                            if (tamanho > 4) fs.Seek(lerU32(), SeekOrigin.Begin);
                            tags[tag] = lerU16();
                        }
                        else if (tipo == 4) // LONG
                        {
                            uint tamanho = count * 4;
                            if (tamanho > 4) fs.Seek(lerU32(), SeekOrigin.Begin);
                            tags[tag] = lerU32();
                        }

                        fs.Seek(posValor + 4, SeekOrigin.Begin);
                    }

                    string compressao = tags.ContainsKey(259) && COMPRESSOES.ContainsKey(tags[259])
                        ? COMPRESSOES[tags[259]] : "desconhecida (" + (tags.ContainsKey(259) ? tags[259].ToString() : "?") + ")";
                    string fotometrico = tags.ContainsKey(262) && FOTOMETRICOS.ContainsKey(tags[262])
                        ? FOTOMETRICOS[tags[262]] : "desconhecido (" + (tags.ContainsKey(262) ? tags[262].ToString() : "?") + ")";
                    string bits = tags.ContainsKey(258) ? tags[258].ToString() : "?";
                    string amostras = tags.ContainsKey(277) ? tags[277].ToString() : "?";

                    return string.Format("compressão={0}, cor={1}, bits/amostra={2}, amostras/pixel={3}",
                        compressao, fotometrico, bits, amostras);
                }
            }
            catch (Exception ex)
            {
                return "não consegui ler os metadados (" + ex.Message + ")";
            }
        }

        private void ConverterCdr(dynamic app, string caminho, string caminhoSaida, bool redimensionarParaSite)
        {
            dynamic doc = null;
            try
            {
                doc = app.OpenDocument(caminho, 0);
                dynamic pagina = doc.ActivePage;

                // ExportArea precisa ser o tamanho real da pagina: um Rect vazio faz o Corel
                // recortar a exportacao so no contorno do desenho, nao na pagina inteira.
                dynamic opcoesPaleta = app.CreateStructPaletteOptions();
                dynamic area = app.CreateRect(0, 0, pagina.SizeWidth, pagina.SizeHeight);

                dynamic filtro = doc.ExportBitmap(
                    caminhoSaida, (int)cdrFilter.cdrPNG, (int)cdrExportRange.cdrCurrentPage, (int)cdrImageType.cdrRGBColorImage,
                    0, 0, 300, 300, (int)cdrAntiAliasingType.cdrNormalAntiAliasing,
                    false, true, true, true, (int)cdrCompressionType.cdrCompressionZIP,
                    opcoesPaleta, area);
                filtro.Finish();
                doc.Close();
                doc = null;

                using (var exportado = new System.Drawing.Bitmap(caminhoSaida))
                {
                    SalvarComoPng(exportado, caminhoSaida, redimensionarParaSite);
                }
            }
            finally
            {
                try { if (doc != null) doc.Close(); } catch { }
            }
        }

        public void Converter(string pastaOrigem, string pastaDestino, bool redimensionarParaSite, bool somenteTiff)
        {
            btnIniciar.Enabled = false;
            btnCancelar.Enabled = true;
            cancelado = false;

            // Só um dos dois por vez — nunca abre o CorelDRAW no modo "somente
            // TIFF", pra poder rodar junto com o desenhista trabalhando ao vivo.
            var cdrs = somenteTiff ? new string[0] : Directory.GetFiles(pastaOrigem, "*.cdr");
            var tiffs = somenteTiff
                ? Directory.GetFiles(pastaOrigem, "*.tif").Concat(Directory.GetFiles(pastaOrigem, "*.tiff")).Distinct().ToArray()
                : new string[0];

            progress.Minimum = 0;
            progress.Maximum = Math.Max(cdrs.Length + tiffs.Length, 1);
            progress.Value = 0;

            Log(somenteTiff
                ? string.Format("Modo: somente TIFF/TIFF — encontrados {0} arquivo(s).", tiffs.Length)
                : string.Format("Modo: somente CDR — encontrados {0} arquivo(s).", cdrs.Length));
            Log(redimensionarParaSite
                ? string.Format("Qualidade: redimensionar pra {0}x{0} (tamanho do site).", TAMANHO_SITE_PX)
                : "Qualidade: máxima (sem redimensionar).");

            dynamic app = null;
            if (cdrs.Length > 0)
            {
                Log("Abrindo o CorelDRAW...");
                try
                {
                    // CorelDRAW.Application tem que ser criado por ProgID (late-bound):
                    // a criacao por tipo forte (CLSID embutido no assembly de interop) falha
                    // com REGDB_E_CLASSNOTREG nesta instalacao (CorelDRAW 2026).
                    Type corelType = Type.GetTypeFromProgID("CorelDRAW.Application");
                    app = Activator.CreateInstance(corelType);
                    app.Visible = true;
                }
                catch (Exception ex)
                {
                    Log("ERRO: nao consegui abrir o CorelDRAW. " + ex.Message);
                    btnIniciar.Enabled = true;
                    btnCancelar.Enabled = false;
                    return;
                }
            }

            int convertidos = 0;
            int total = cdrs.Length + tiffs.Length;
            int atual = 0;

            foreach (var caminho in cdrs)
            {
                if (cancelado) break;
                atual++;
                string nome = Path.GetFileName(caminho);
                string saida = Path.Combine(pastaDestino, Path.GetFileNameWithoutExtension(caminho) + ".png");
                labelProgresso.Text = string.Format("Arquivo {0} de {1} — {2}", atual, total, nome);
                Log("Convertendo " + nome + "...");
                try
                {
                    ConverterCdr(app, caminho, saida, redimensionarParaSite);
                    convertidos++;
                    Log("  OK -> " + Path.GetFileName(saida));
                }
                catch (Exception ex)
                {
                    Log("  FALHOU: " + ex.Message);
                }
                progress.Value++;
            }

            foreach (var caminho in tiffs)
            {
                if (cancelado) break;
                atual++;
                string nome = Path.GetFileName(caminho);
                string saida = Path.Combine(pastaDestino, Path.GetFileNameWithoutExtension(caminho) + ".png");
                labelProgresso.Text = string.Format("Arquivo {0} de {1} — {2}", atual, total, nome);
                Log("Convertendo " + nome + "...");
                try
                {
                    ConverterTiff(caminho, saida, redimensionarParaSite);
                    convertidos++;
                    Log("  OK -> " + Path.GetFileName(saida));
                }
                catch (Exception ex)
                {
                    Log("  FALHOU: " + ex.Message + " [" + DescreverTiff(caminho) + "]");
                }
                progress.Value++;
            }

            if (app != null)
            {
                try { app.Quit(); } catch { }
            }

            labelProgresso.Text = cancelado
                ? string.Format("Cancelado: {0} de {1} convertido(s) até agora.", convertidos, total)
                : string.Format("Concluído: {0} de {1} convertido(s).", convertidos, total);
            Log("");
            Log(labelProgresso.Text);
            btnIniciar.Enabled = true;
            btnCancelar.Enabled = false;
        }

        [STAThread]
        public static void Main(string[] args)
        {
            // Modo linha de comando (origem, destino, [qualidade], [tipo]) roda sem
            // interface, usado para testes automatizados. qualidade = "site"
            // redimensiona pra TAMANHO_SITE_PX, qualquer outro valor (ou omitido) usa
            // qualidade máxima. tipo = "tiff" converte só TIFF, qualquer outro valor
            // (ou omitido) converte só CDR. Uso normal: duplo-clique, sem
            // argumentos, abre a janela.
            if (args.Length >= 2)
            {
                var form = new MainForm();
                bool redimensionar = args.Length >= 3 && string.Equals(args[2], "site", StringComparison.OrdinalIgnoreCase);
                bool somenteTiff = args.Length >= 4 && string.Equals(args[3], "tiff", StringComparison.OrdinalIgnoreCase);
                try
                {
                    form.Converter(args[0], args[1], redimensionar, somenteTiff);
                }
                catch (Exception ex)
                {
                    File.AppendAllText(LogFilePath, "ERRO GERAL: " + ex + Environment.NewLine);
                }
                return;
            }

            System.Windows.Forms.Application.EnableVisualStyles();
            System.Windows.Forms.Application.Run(new MainForm());
        }
    }
}
