using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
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
            btnIniciar = new Button { Text = "Selecionar pastas e converter", Dock = DockStyle.Top, Height = 40 };
            btnIniciar.Click += BtnIniciar_Click;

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
            Controls.Add(btnIniciar);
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

        private static readonly string LogFilePath = Path.Combine(
            Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "log.txt");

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

        private void ConverterTiff(string caminho, string caminhoSaida, bool redimensionarParaSite)
        {
            using (var bitmap = new System.Drawing.Bitmap(caminho))
            {
                SalvarComoPng(bitmap, caminhoSaida, redimensionarParaSite);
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
                    return;
                }
            }

            int convertidos = 0;
            int total = cdrs.Length + tiffs.Length;
            int atual = 0;

            foreach (var caminho in cdrs)
            {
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
                    Log("  FALHOU: " + ex.Message);
                }
                progress.Value++;
            }

            if (app != null)
            {
                try { app.Quit(); } catch { }
            }

            labelProgresso.Text = string.Format("Concluído: {0} de {1} convertido(s).", convertidos, total);
            Log("");
            Log(labelProgresso.Text);
            btnIniciar.Enabled = true;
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
