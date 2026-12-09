using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using VGCoreInterop;

[assembly: AssemblyTitle("Conversor CDR para PNG")]
[assembly: AssemblyProduct("Conversor CDR para PNG - LC Confeccoes")]
[assembly: AssemblyCompany("Enrique Canato")]
[assembly: AssemblyCopyright("Desenvolvido por Enrique Canato")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace ConversorCDR
{
    public class MainForm : Form
    {
        private TextBox log;
        private ProgressBar progress;
        private Button btnIniciar;

        public MainForm()
        {
            Text = "Conversor de CDR para PNG - Desenvolvido por Enrique Canato";
            Width = 640;
            Height = 420;
            StartPosition = FormStartPosition.CenterScreen;

            log = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Dock = DockStyle.Fill,
                Font = new System.Drawing.Font("Consolas", 9)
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
                Text = "Clique no botao abaixo: primeiro selecione a pasta onde estao os arquivos .cdr; "
                     + "em seguida, selecione a pasta de destino onde os .png convertidos serao salvos.",
                Dock = DockStyle.Top,
                Height = 44,
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter,
                Padding = new Padding(10, 0, 10, 0)
            };

            Controls.Add(log);
            Controls.Add(rodape);
            Controls.Add(progress);
            Controls.Add(btnIniciar);
            Controls.Add(instrucoes);
        }

        private void BtnIniciar_Click(object sender, EventArgs e)
        {
            using (var fbdOrigem = new FolderBrowserDialog { Description = "Selecione a pasta com os arquivos .cdr" })
            {
                if (fbdOrigem.ShowDialog() != DialogResult.OK) return;
                using (var fbdDestino = new FolderBrowserDialog { Description = "Selecione a pasta onde salvar os PNG convertidos" })
                {
                    if (fbdDestino.ShowDialog() != DialogResult.OK) return;
                    Converter(fbdOrigem.SelectedPath, fbdDestino.SelectedPath, false);
                }
            }
        }

        // O PNG exportado pelo CorelDRAW nao usa compressao eficiente (arquivos de dezenas
        // de MB). Reabrir e regravar com o codificador PNG do Windows reduz bastante o
        // tamanho sem alterar nenhum pixel (reencode sem perdas, mesmo formato).
        private static void ComprimirPng(string caminho)
        {
            byte[] bytes;
            using (var bmp = new System.Drawing.Bitmap(caminho))
            using (var ms = new MemoryStream())
            {
                bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                bytes = ms.ToArray();
            }
            File.WriteAllBytes(caminho, bytes);
        }

        private static readonly string LogFilePath = Path.Combine(
            Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location), "log.txt");

        private void Log(string msg)
        {
            log.AppendText(msg + Environment.NewLine);
            File.AppendAllText(LogFilePath, msg + Environment.NewLine);
            System.Windows.Forms.Application.DoEvents();
        }

        public void Converter(string pastaOrigem, string pastaDestino, bool fecharAoFinalizar)
        {
            btnIniciar.Enabled = false;
            var arquivos = Directory.GetFiles(pastaOrigem, "*.cdr");
            progress.Minimum = 0;
            progress.Maximum = Math.Max(arquivos.Length, 1);
            progress.Value = 0;

            Log(string.Format("Encontrados {0} arquivo(s) .cdr.", arquivos.Length));
            Log("Abrindo o CorelDRAW...");

            // CorelDRAW.Application tem que ser criado por ProgID (late-bound):
            // a criacao por tipo forte (CLSID embutido no assembly de interop) falha
            // com REGDB_E_CLASSNOTREG nesta instalacao (CorelDRAW 2026).
            dynamic app;
            try
            {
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

            int convertidos = 0;
            foreach (var caminho in arquivos)
            {
                string nome = Path.GetFileName(caminho);
                string saida = Path.Combine(pastaDestino, Path.GetFileNameWithoutExtension(caminho) + ".png");
                Log("Convertendo " + nome + "...");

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
                        saida, (int)cdrFilter.cdrPNG, (int)cdrExportRange.cdrCurrentPage, (int)cdrImageType.cdrRGBColorImage,
                        0, 0, 300, 300, (int)cdrAntiAliasingType.cdrNormalAntiAliasing,
                        false, true, true, true, (int)cdrCompressionType.cdrCompressionZIP,
                        opcoesPaleta, area);
                    filtro.Finish();
                    doc.Close();
                    doc = null;

                    ComprimirPng(saida);

                    convertidos++;
                    Log("  OK -> " + Path.GetFileName(saida));
                }
                catch (Exception ex)
                {
                    Log("  FALHOU: " + ex.Message);
                    try { if (doc != null) doc.Close(); } catch { }
                }

                progress.Value++;
            }

            if (fecharAoFinalizar)
            {
                try { app.Quit(); } catch { }
            }

            Log("");
            Log(string.Format("Concluido: {0} de {1} convertido(s).", convertidos, arquivos.Length));
            btnIniciar.Enabled = true;
        }

        [STAThread]
        public static void Main(string[] args)
        {
            // Modo linha de comando (2 argumentos: pasta origem, pasta destino) roda sem interface,
            // usado para testes automatizados. Uso normal: duplo-clique, sem argumentos, abre a janela.
            if (args.Length == 2)
            {
                var form = new MainForm();
                try
                {
                    form.Converter(args[0], args[1], false);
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
