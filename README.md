# Conversor CDR para PNG

Ferramenta simples para converter, em lote, arquivos `.cdr` (CorelDRAW) em
imagens `.png` com fundo transparente, usando o próprio motor do CorelDRAW
para garantir fidelidade ao arquivo original.

## Requisitos

- Windows
- **CorelDRAW 2026 instalado e licenciado** na mesma máquina (a ferramenta
  controla o CorelDRAW por automação para fazer a conversão — não funciona
  sem ele instalado)

## Como usar

1. Baixe os dois arquivos abaixo e coloque-os **na mesma pasta**:
   - `ConversorCDR.exe`
   - `VGCoreInterop.dll`
2. Dê duplo-clique em `ConversorCDR.exe`.
3. Clique em **"Selecionar pastas e converter"**.
4. Escolha a pasta com os arquivos `.cdr` e, em seguida, a pasta onde deseja
   salvar os `.png` convertidos.
5. Acompanhe o andamento na janela — cada arquivo convertido (ou que falhar)
   aparece na lista, junto com uma barra de progresso.
6. Ao final, um resumo mostra quantos arquivos foram convertidos com sucesso.
   Um arquivo `log.txt` é criado ao lado do `.exe` com o mesmo histórico.

As imagens são exportadas em 300 DPI, com fundo transparente, e passam por
uma recompressão sem perdas para reduzir o tamanho final do arquivo.

## Observações

- O `VGCoreInterop.dll` é obrigatório e precisa estar sempre na mesma pasta
  do `.exe`.
- A primeira execução pode abrir o CorelDRAW em segundo plano — isso é
  esperado, é ele quem faz a conversão de verdade.

---

Desenvolvido por **Enrique Canato**.
