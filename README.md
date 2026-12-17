# Conversor de Imagens para PNG/WebP

Ferramenta simples para converter, em lote, arquivos `.cdr` (CorelDRAW) e
`.tif`/`.tiff` em imagens `.png` ou `.webp`. Os `.cdr` usam o próprio motor do
CorelDRAW (por automação) para garantir fidelidade ao arquivo original; os
TIF/TIFF são convertidos direto, sem precisar do CorelDRAW.

## Requisitos

- Windows
- **CorelDRAW 2026 instalado e licenciado** na mesma máquina — só é
  necessário se a pasta tiver arquivos `.cdr`. Se só tiver TIF/TIFF, a
  ferramenta funciona sem o CorelDRAW instalado.

## Como usar

1. Baixe o `ConversorCDR.exe` da aba [Releases](../../releases) — é um
   arquivo único, não precisa de mais nada na pasta nem de .NET instalado
   na máquina.
2. Dê duplo-clique em `ConversorCDR.exe`.
3. Escolha o que converter:
   - **Somente TIFF/TIFF** — não abre o CorelDRAW. Pode rodar com o
     desenhista trabalhando normalmente no Corel ao mesmo tempo.
   - **Somente CDR** — abre o CorelDRAW por automação. Só rode quando
     ninguém mais estiver usando o Corel (ex.: fim do expediente), porque
     a automação usa a mesma instância do programa.
4. Escolha o modo de qualidade:
   - **Qualidade máxima** — não redimensiona, converte pra PNG.
   - **Tamanho do site** — redimensiona pra caber em 600x600 (preserva a
     proporção, nunca amplia imagem menor) e salva em **WebP** — mantém a
     transparência e fica bem mais leve que PNG, carrega mais rápido no
     4G do celular.
5. Clique em **"Selecionar pastas e converter"**.
6. Escolha a pasta com os arquivos e, em seguida, a pasta onde deseja salvar
   os `.png` convertidos.
7. Acompanhe o andamento na janela — mostra o arquivo atual, o progresso da
   pasta toda, e cada conversão (ou falha) aparece na lista. Se um arquivo
   TIFF falhar, a linha de erro já mostra o motivo mais provável (ex.:
   compressão ou modo de cor que o Windows não suporta), sem precisar
   adivinhar.
8. Pode clicar em **"Cancelar"** a qualquer momento — para depois de
   terminar o arquivo que está sendo convertido no momento.
9. Ao final, um resumo mostra quantos arquivos foram convertidos com sucesso.
   Um arquivo `log.txt` é criado ao lado do `.exe` com o mesmo histórico.

Os `.cdr` são exportados em 300 DPI e passam por uma recompressão sem perdas
pra reduzir o tamanho final do arquivo; esse mesmo passo de recompressão vale
pros TIF/TIFF convertidos.

## Observações

- TIFF em CMYK (comum em arquivo de gráfica/impressão exportado do
  CorelDRAW) agora converte normalmente — antes dava erro
  "Parâmetro inválido" porque o Windows não lê TIFF em CMYK.
- A primeira execução com arquivos `.cdr` pode abrir o CorelDRAW em segundo
  plano — isso é esperado, é ele quem faz essa conversão de verdade.

---

Desenvolvido por **Enrique Canato**.
