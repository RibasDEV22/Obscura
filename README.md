# Obscura

**Minimalista em funcionalidades. Rigoroso em segurança.**

Launcher Windows x64 em C# / .NET 10 Native AOT. Código GPL-3.0. O executável não contém Tor, Sandboxie, drivers nem serviços. Não oferece anonimato absoluto: rede, conta, navegador e sistema têm riscos próprios.

## Funcionamento

Ao abrir `Obscura.exe`, o programa consulta Defender e Firewall, verifica os arquivos indicados por SHA-256, valida a assinatura Authenticode de `Start.exe`, exige os serviços `SbieSvc` e `SbieDrv` e faz um teste temporário de leitura em Documentos. Se a caixa conseguir ler o arquivo de teste, a abertura é bloqueada. Se tudo passar, chama o `Start.exe` oficial com `/box:<nome>` para iniciar o Tor Browser. O Obscura termina após a confirmação; não mantém serviço nem monitor permanente.

Não solicita privilégios administrativos, não armazena contas, não executa scripts baixados e não altera as configurações do Tor, do Windows ou do Sandboxie. O teste temporário escreve 32 bytes em Documentos e apaga o arquivo ao terminar.

## Preparação

1. Instale o [Sandboxie Plus](https://sandboxie-plus.com/downloads/) oficial e crie uma caixa chamada `Obscura`. Nas opções da caixa, bloqueie **leitura** da pasta Documentos em *Resource Access > Files > Closed*. Faça a configuração sem desabilitar proteções do Windows. O teste de leitura confirma somente essa restrição específica, não todas as regras de isolamento.
2. Baixe o [Tor Browser](https://www.torproject.org/download/) oficial, obtenha o arquivo `.asc` correspondente e [confira sua assinatura OpenPGP](https://support.torproject.org/tor-browser/getting-started/verifying-tor-browser/) com GnuPG e a impressão digital publicada pelo Tor Project. Anote a origem e a versão verificadas. A assinatura do instalador valida o pacote; o hash de `firefox.exe` detecta mudanças *depois* da instalação, mas não prova sozinho a origem da instalação.
3. Copie `obscura.conf.example` para `obscura.conf` ao lado do executável. Preencha caminhos absolutos para `Browser\firefox.exe` e `Start.exe`, nome da caixa e hashes SHA-256 obtidos **após** conferir os pacotes oficiais. No PowerShell: `Get-FileHash 'C:\caminho\arquivo.exe' -Algorithm SHA256`. Não use hashes compartilhados por terceiros como prova de origem.
4. Execute `Obscura.exe`. Para salvar um diagnóstico local, use `Obscura.exe --diagnose C:\caminho\relatorio.txt`. O relatório não é enviado para lugar nenhum. Evite colocar caminhos pessoais no arquivo compartilhado com terceiros.

Opcionalmente, configure `ProtonVpnExe`/`ProtonVpnSha256` e `GpgExe`/`GpgSha256` para detectar modificações nesses executáveis assinados. Isso **não** valida uma conexão VPN ativa, o Kill Switch ou a assinatura de um pacote Tor. O [Tor Project desaconselha combinar Tor Browser com VPN](https://support.torproject.org/tor-browser/general/vpn-with-tor/) sem entender a configuração e seus riscos. O Obscura não altera proxy, SOCKS, DNS, WebRTC ou opções internas do Tor Browser.

O arquivo `obscura.conf` é local e ignorado pelo Git. Tor Browser pode se atualizar por seu mecanismo próprio; depois de uma atualização validada, atualize o hash correspondente. O launcher portátil depende das instalações oficiais do Sandboxie (serviço e driver) e do Tor Browser; não transforma essas dependências em programas portáteis.

## Build e testes

Windows x64 com SDK .NET 10 e ferramentas C++ de link para Native AOT:

```powershell
dotnet restore tests/Obscura.Tests/Obscura.Tests.csproj
dotnet build tests/Obscura.Tests/Obscura.Tests.csproj -c Release -warnaserror
dotnet run --project tests/Obscura.Tests/Obscura.Tests.csproj -c Release --no-build
dotnet publish src/Obscura/Obscura.csproj -c Release -r win-x64 --self-contained true -o out
```

O workflow em `main` executa restore, auditoria de pacotes, análise estática, testes e publish AOT; disponibiliza o `.exe`, SHA-256 e manifesto como artifacts. Não publica releases. O SDK tem versão base definida em `global.json`; ações e runner têm versões indicadas no YAML. O manifesto registra o hash exato de cada build, não garante igualdade byte a byte entre runners.

## Estado da implementação

| Componente | Estado | Limite |
| --- | --- | --- |
| Integrity Core | Implementado; teste de mutação local | Hashes configurados pelo usuário são âncoras locais; validação independente de origem exige conferir pacote assinado. |
| System Guard | Implementado; teste real de Windows pendente | Defender e três perfis do Firewall consultados via PowerShell local; Exploit Protection apenas avisa. |
| Isolation Guard | Implementado; teste real de caixa pendente | Testa negação de leitura em Documentos; não certifica a política inteira do Sandboxie. |
| Browser Guard | Implementado parcialmente | Verifica `firefox.exe` por hash; nenhuma verificação automática do instalador Tor assinado. |
| Credential Guard | Implementado por ausência de coleta | Sem credenciais, login ou identidade automatizada. |
| Runtime Monitor | Parcial | Detecta falha do `Start.exe` e evita duplicação do launcher; não acompanha Tor após sair. |
| Fail-Safe Core | Implementado | Ausência de arquivos, alterações ou estado desconhecido de Defender/Firewall/caixa bloqueia a abertura. |
| Update Guard | Pendente | Nenhum download ou atualização automática; atualizar por meios oficiais. |
| Proton VPN e GnuPG | Detecção opcional implementada | Hash e Authenticode dos executáveis configurados; estado do túnel e assinatura do pacote ainda manuais. |

### Medições pendentes

O tamanho do `.exe` fica no `build-manifest.json`. RAM abaixo de 20 MB, CPU ociosa próxima de zero e tempo de inicialização precisam ser medidos em Windows real. O launcher normalmente termina após iniciar o navegador, por isso consumo em repouso durante uma sessão não se aplica ao Obscura. Essas metas não foram presumidas como cumpridas.

### Limites de segurança

Este lançamento não garante que um hash digitado corresponda a um pacote oficial. A validação Authenticode do Sandboxie usa a cadeia de confiança do Windows, enquanto o hash fixado detecta mudanças locais. Entre verificar os arquivos e abri-los existe uma pequena janela de troca; não use uma pasta compartilhada por usuários não confiáveis. O teste de Documentos não cobre outras pastas, rede, clipboard nem acessos permitidos por exceções. Revise a caixa do Sandboxie manualmente. Se uma proteção não puder ser consultada, o Obscura bloqueia a abertura e mostra o diagnóstico.

## Recursos oficiais

- [Tor Project: verificação de assinatura](https://support.torproject.org/tor-browser/getting-started/verifying-tor-browser/)
- [Sandboxie Plus: sintaxe de Start.exe](https://sandboxie-plus.com/sandboxie/startcommandline/)
- [Sandboxie Plus: ClosedFilePath](https://sandboxie-plus.com/sandboxie/closedfilepath/)
- [Microsoft: Native AOT](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)
- [Microsoft: WinVerifyTrust](https://learn.microsoft.com/windows/win32/api/wintrust/nf-wintrust-winverifytrust)
