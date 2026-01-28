# JARVIS BRAIN AI v5.0 - Unified Brain & UI

O **JARVIS BRAIN** é um ecossistema de Inteligência Artificial autônomo projetado para o **controle total e automação inteligente** de sistemas Windows e dispositivos conectados. O objetivo central deste projeto é colocar o poder de gerenciamento de hardware, rede e software diretamente nas mãos de uma I.A., permitindo que ela opere o computador como um usuário avançado (ou até mesmo como um administrador de sistemas) faria.

## ⚠️ AVISO DE SEGURANÇA CRÍTICO (ERRO ZERO)

**ESTE SOFTWARE É UMA FERRAMENTA DE CONTROLE TOTAL E NÃO POSSUI TRAVAS DE SEGURANÇA.**

1.  **Acesso Irrestrito**: O projeto foi desenhado para dar à I.A. todos os privilégios possíveis. O `JarvisWrapper` pode manipular o Kernel, interceptar tráfego de rede, gerenciar drivers e acessar qualquer arquivo.
2.  **Risco de Automação**: Ao dar autonomia para a I.A. executar comandos, você aceita o risco de que uma interpretação errada ou uma "alucinação" da I.A. possa resultar na deleção de pastas do sistema, formatação de drives ou exposição de dados sensíveis na rede.
3.  **Uso por Conta e Risco**: Não há garantias. O uso deste software em máquinas de produção ou com dados críticos é extremamente perigoso. Recomendamos o uso apenas em máquinas de teste ou ambientes controlados.

---

## 🏗️ O Coração do Projeto: JarvisWrapper

O **JarvisWrapper** é o motor de execução em C# (Core .NET 9.0) que atua como a ponte de baixo nível entre o cérebro da I.A. (Python) e o Windows. Enquanto o Python lida com a lógica e o raciocínio, o Wrapper lida com a "força bruta".

### Funções Principais do Wrapper:
- **Kernel & Win32**: Chamadas diretas de API via P/Invoke para manipulação de janelas, processos e memória.
- **Hardware I/O**: Controle e monitoramento de USB (bloqueio/ejeção), Bluetooth, bateria, temperatura e sensores de hardware.
- **Rede Progressiva**: Manipulação de regras de firewall em tempo real e envio de pacotes brutos (Raw Sockets).
- **Visão e Audição**: Captura de webcam, gravação de áudio do sistema/microfone e OCR (reconhecimento de texto na tela).
- **Escalação de Privilégios**: Técnicas integradas de bypass de UAC e execução como `SYSTEM`.

### Como Compilar o Wrapper:
Se você precisar modificar o motor em C# (`/JarvisWrapper`), siga estes passos:
1.  Tenha o **.NET 9.0 SDK** instalado no Windows.
2.  Navegue até a pasta `JarvisWrapper/`.
3.  Execute:
```powershell
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o ../publish
```
*Isso gerará o `JarvisWrapper.exe` atualizado na pasta de publicação.*

### Compilação Automatizada (Recomendado):
A forma mais simples de gerar o executável final é usando o script de automação em batch, que faz todo o trabalho pesado por você:

1.  Execute o arquivo `COMPILE_TO_WINDOWS.bat`.
2.  O script irá:
    - Criar o ambiente virtual e instalar dependências.
    - Compilar o motor C# (JarvisWrapper).
    - Empacotar tudo em um único `.exe` via PyInstaller.
    - Limpar os arquivos temporários e abrir a pasta com o resultado.
3.  O resultado estará na pasta `dist/JarvisAI.exe`.

---

## 🚀 Como Rodar e Compilar Manualmente

### Requisitos de SDKs:
- **Python 3.10+**: Para o cérebro e interface.
- **.NET 9.0 Runtime**: Para rodar o Wrapper.
- **Node.js**: Necessário para as ferramentas de busca MCP (DuckDuckGo/Fetch).
- **Google GenAI SDK**: Para o modelo Gemini 2.5 Flash.

### Instalação:
```powershell
pip install -r requirements.txt
```

### Execução:
```powershell
python jarvis_brain.py
```

### Compilação do Executável Final:
O projeto usa o PyInstaller para criar um arquivo único que já contém o `JarvisWrapper` embutido:
```powershell
python build_exe.py
```

---

## 🦾 Objetivo: Controle e Automação Inteligente

O JARVIS BRAIN é construído sobre a filosofia de que a I.A. deve ser capaz de interagir com o mundo digital de forma proativa. 
- **Automação de Dispositivos**: Gerencie periféricos, bloqueie portas USB por voz, ou configure regras de hardware dinamicamente.
- **Monitoramento Inteligente**: A I.A. pode vigiar processos, mudanças em arquivos ou até o que aparece na sua tela e reagir automaticamente.
- **Controle Total**: O sistema não pergunta "posso?", ele pergunta "onde e quando?".

---
*Desenvolvido para transformar a interação Homem-Máquina em uma parceria autônoma de alto nível.*

## 🤖 O Bot e o Wrapper

### O Bot (AI Brain)
A IA foi programada com uma "Filosofia de Autonomia". Ela possui instruções de sistema que a permitem pensar antes de agir, avaliar riscos (embora não os bloqueie sem ordem expressa) e escolher a melhor ferramenta para cada tarefa, seja um script Python temporário ou um comando via PowerShell.

### O Wrapper (O Motor)
O `JarvisWrapper` é a interface técnica entre a IA e o computador. Ele é capaz de executar ações que scripts Python comuns teriam dificuldade, como interações complexas com janelas do Windows, drivers de hardware e pacotes de rede brutos.

---
*JARVIS: "Sempre ao seu serviço, mas use com sabedoria. O controle total é agora seu."*
