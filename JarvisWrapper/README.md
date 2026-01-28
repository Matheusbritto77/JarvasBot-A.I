# JarvisWrapper v3.0 - Ultimate System Control Wrapper

**JarvisWrapper** é um executável C# de alto desempenho projetado para atuar como uma ponte entre uma I.A. (como o Jarvis) e o Sistema Operacional Windows. Ele fornece acesso de baixo nível ao kernel, hardware, rede e UI do sistema, permitindo automação total da máquina sem restrições.

---

## 🚀 Recursos Principais

### Controle Básico
- **Kernel Access**: Chamadas diretas à Win32 API via P/Invoke (`kernel32.dll`, `user32.dll`, `ntdll.dll`, etc.)
- **Privilege Escalation**: Ativa automaticamente `SeDebugPrivilege`, `SeShutdownPrivilege` e outros tokens de alto nível
- **Hardware/Kernel Control**: Monitora CPU, RAM, GPU, Placa-mãe, BIOS, Bateria e Temperatura via WMI
- **Process & Memory**: Suspende/Resume processos, lê/escreve memória diretamente, force kill
- **Network & Firewall**: Gerencia interfaces, conexões ativas e regras dinâmicas de firewall
- **UI & Automation**: Controle de mouse/teclado, manipula estados de janelas, captura screenshots/pixels
- **Registry & Services**: CRUD completo no Registro do Windows e gerenciamento de ciclo de vida de serviços

### 🆕 Recursos Avançados (v3.0)

#### 📡 Monitoramento de Eventos em Tempo Real
- **FileWatcher**: Monitora criação/modificação/exclusão de arquivos em diretórios específicos
- **ProcessWatcher**: Notifica quando processos são iniciados ou finalizados
- **ClipboardWatcher**: Captura automaticamente dados copiados para a área de transferência

#### 🎥 Multimídia e Visão
- **Captura de Webcam**: Tira fotos da webcam integrada ou externa
- **Gravação de Áudio**: Captura áudio do microfone ou sistema (loopback)
- **OCR (Optical Character Recognition)**: Extrai texto de imagens e regiões da tela
- **Screenshot Avançado**: Captura tela inteira, janelas específicas ou regiões personalizadas

#### 🔐 Persistência e Stealth
- **Auto-Start**: Registra-se no Registro (Run keys) ou cria Tarefas Agendadas
- **UAC Bypass**: Técnicas para executar com privilégios elevados sem pop-ups UAC
- **Stealth Mode**: Oculta janelas e processos da lista de tarefas
- **Run as SYSTEM**: Executa comandos com privilégios de SYSTEM/TrustedInstaller

#### 🤖 Otimização para I.A.
- **Context Snapshot**: JSON compacto com estado completo do sistema (CPU, RAM, processos ativos, arquivos recentes)
- **Dynamic C# Execution**: Compila e executa código C# em tempo real enviado pela I.A.
- **AI Suggestions**: Análise proativa do sistema com recomendações automáticas
- **System Behavior Analysis**: Monitora padrões de uso de CPU/RAM ao longo do tempo

#### 🔌 Controle de Hardware I/O
- **USB Control**: Lista, ejeta, desabilita dispositivos USB conectados
- **Bluetooth**: Scanneia e gerencia dispositivos Bluetooth
- **USB History**: Rastreia histórico de dispositivos conectados
- **USB Blocking**: Bloqueia/desbloqueia acesso a armazenamento USB

#### ⚙️ Acesso ao Kernel e Drivers
- **IOCTL Interface**: Envia comandos diretos para drivers via DeviceIoControl
- **Driver Installation**: Instala, carrega e descarrega drivers de kernel (`.sys`)
- **Raw Sockets**: Envia pacotes de rede brutos para análise ou testes de segurança
- **Kernel Modules**: Lista drivers e módulos carregados no kernel

---

## 🛠 Installation & Build

### Prerequisites
- .NET 9.0 SDK
- Windows OS (Admin rights recommended for full functionality)

### Compiling to EXE
To build the project and publish it as a single executable:

```powershell
# Restore dependencies
dotnet restore

# Build in Release mode
dotnet build --configuration Release

# Publish as a single-file EXE
dotnet publish --configuration Release --output .\publish
```

The executable will be located in the `.\publish` folder.

---

## 📖 Usage Guide

JarvisWrapper supports two modes of execution: **CLI Command Mode** and **Interactive JSON Mode**.

### 1. CLI Command Mode
Execute a single command directly from the terminal. Arguments are separated by the pipe `|` character.

```powershell
# Example: List files in C:\
.\JarvisWrapper.exe ls C:\

# Example: Copy a file
.\JarvisWrapper.exe cp source.txt|destination.txt

# Example: Show an alert
.\JarvisWrapper.exe alert Hello World
```

### 2. Interactive JSON Mode
Run the executable without arguments. It will wait for JSON input on `stdin`, making it perfect for integration with AI scripts (Python, Node.js, etc.).

**Input Format:**
```json
{"Action": "ls", "Payload": "C:\\"}
```

**Output Format:**
Returns result as a JSON string (for complex data) or a simple text confirmation.

---

## 📋 Command Reference

| Category | Commands | Description |
| :--- | :--- | :--- |
| **Files** | `ls`, `pwd`, `cd`, `mkdir`, `rmdir`, `touch`, `cat`, `rm`, `cp`, `mv`, `file_info`, `search_files`, `hash`, `drives`, `takeown` | Full file system management |
| **Processes**| `ps`, `proc_info`, `kill`, `force_kill`, `suspend`, `resume`, `priority`, `start`, `start_admin`, `read_mem` | Deep process manipulation |
| **Shell** | `cmd`, `powershell`, `run_script`, `open_cmd`, `open_psh`, `run`, `run_admin`, `getenv`, `setenv`, `env`, `wmic` | Execute system scripts and shell env |
| **System** | `shutdown`, `restart`, `sleep`, `hibernate`, `lock`, `logoff`, `sysinfo`, `empty_trash`, `block_input` | Machine state & health control |
| **Network** | `net_interfaces`, `net_stats`, `ping`, `connections`, `flushdns`, `routes`, `firewall_add/del/on/off` | Network and security management |
| **Window** | `windows`, `show_window`, `focus`, `move_window`, `close_window`, `cursor_pos`, `set_cursor`, `click`, `type` | GUI automation (Mouse/KB) |
| **Service** | `services`, `service_status`, `service_start`, `service_stop`, `service_restart`, `service_config` | Windows Service management |
| **Registry** | `reg_read`, `reg_write`, `reg_delete`, `reg_list`, `reg_create_key`, `reg_export`, `reg_import` | Direct registry access |
| **Hardware** | `cpu_info`, `mem_info`, `disk_info`, `gpu_info`, `mobo_info`, `bios_info`, `battery`, `temp`, `hardware` | Detailed hardware specs & sensors |
| **Screen** | `screenshot`, `capture_window`, `capture_region`, `pixel`, `screen_info` | Screen vision & data extraction |

---

## 🔒 Security Note
This tool is extremely powerful and designed for **personal use** on machines you own. It bypasses many standard restrictions. Ensure you run it as **Administrator** to unlock all hardware and kernel features.

---
*Created for the Jarvis Personal Assistant Project.*
