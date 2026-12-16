# Conversor de Imagens para PNG

Ferramenta simples para converter, em lote, arquivos `.cdr` (CorelDRAW) e
`.tif`/`.tiff` em imagens `.png`. Os `.cdr` usam o próprio motor do CorelDRAW
(por automação) para garantir fidelidade ao arquivo original; os TIF/TIFF são
convertidos direto, sem precisar do CorelDRAW.

## Requisitos

- Windows
- **CorelDRAW 2026 instalado e licenciado** na mesma máquina — só é
  necessário se a pasta tiver arquivos `.cdr`. Se só tiver TIF/TIFF, a
  ferramenta funciona sem o CorelDRAW instalado.

## Como usar

1. Baixe os dois arquivos abaixo e coloque-os **na mesma pasta**:
   - `ConversorCDR.exe`
   - `VGCoreInterop.dll`
2. Dê duplo-clique em `ConversorCDR.exe`.
3. Escolha o modo de saída:
   - **Qualidade máxima** — não redimensiona, só converte pra PNG.
   - **Tamanho do site** — redimensiona pra caber em 600x600 (preserva a
     proporção, nunca amplia imagem menor), do jeito que o site usa.
4. Clique em **"Selecionar pastas e converter"**.
5. Escolha a pasta com os arquivos `.cdr` e/ou `.tif`/`.tiff` e, em seguida, a
   pasta onde deseja salvar os `.png` convertidos.
6. Acompanhe o andamento na janela — mostra o arquivo atual, o progresso da
   pasta toda, e cada conversão (ou falha) aparece na lista.
7. Ao final, um resumo mostra quantos arquivos foram convertidos com sucesso.
   Um arquivo `log.txt` é criado ao lado do `.exe` com o mesmo histórico.

Os `.cdr` são exportados em 300 DPI e passam por uma recompressão sem perdas
pra reduzir o tamanho final do arquivo; esse mesmo passo de recompressão vale
pros TIF/TIFF convertidos.

## Observações

- O `VGCoreInterop.dll` é obrigatório e precisa estar sempre na mesma pasta
  do `.exe` (mesmo que a pasta só tenha TIF/TIFF).
- A primeira execução com arquivos `.cdr` pode abrir o CorelDRAW em segundo
  plano — isso é esperado, é ele quem faz essa conversão de verdade.

---

Desenvolvido por **Enrique Canato**.
