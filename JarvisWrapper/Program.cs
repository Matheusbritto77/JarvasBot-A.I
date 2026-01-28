using System;
using System.Text.Json;
using JarvisWrapper.Core;
using JarvisWrapper.Modules;

namespace JarvisWrapper
{
    class Program
    {
        static void Main(string[] args)
        {
            PrivilegeManager.EnableAllPrivileges();
            
            if (args.Length > 0)
            {
                string result = HandleCommand(args[0], args.Length > 1 ? string.Join(" ", args, 1, args.Length - 1) : null);
                Console.WriteLine(result);
                return;
            }

            Console.WriteLine("Jarvis Wrapper v2.0 - Full System Control");
            Console.WriteLine("Send JSON commands or type 'help' for commands. Type 'exit' to quit.");
            
            while (true)
            {
                Console.Write("> ");
                string input = Console.ReadLine();
                if (string.IsNullOrEmpty(input)) continue;
                if (input.ToLower() == "exit") break;
                if (input.ToLower() == "help") { ShowHelp(); continue; }

                try
                {
                    if (input.TrimStart().StartsWith("{"))
                    {
                        var cmd = JsonSerializer.Deserialize<CommandRequest>(input);
                        Console.WriteLine(HandleCommand(cmd.Action, cmd.Payload));
                    }
                    else
                    {
                        var parts = input.Split(new[] { ' ' }, 2);
                        Console.WriteLine(HandleCommand(parts[0], parts.Length > 1 ? parts[1] : null));
                    }
                }
                catch (Exception ex) { Console.WriteLine(JsonSerializer.Serialize(new { error = ex.Message })); }
            }
        }

        static string HandleCommand(string action, string payload)
        {
            var p = payload ?? "";
            var args = p.Split('|');
            
            return action.ToLower() switch
            {
                // File Operations
                "ls" or "list_dir" => FileControl.ListDirectory(p.Length > 0 ? p : "."),
                "pwd" => FileControl.GetCurrentDirectory(),
                "cd" => FileControl.SetCurrentDirectory(p),
                "mkdir" => FileControl.CreateDirectory(p),
                "rmdir" => FileControl.DeleteDirectory(p),
                "touch" or "create_file" => FileControl.CreateFile(args[0], args.Length > 1 ? args[1] : ""),
                "cat" or "read_file" => FileControl.ReadFile(p),
                "rm" or "delete_file" => FileControl.DeleteFile(p),
                "cp" or "copy" => FileControl.CopyFile(args[0], args.Length > 1 ? args[1] : args[0] + ".copy"),
                "mv" or "move" => FileControl.MoveFile(args[0], args.Length > 1 ? args[1] : args[0]),
                "file_info" => FileControl.GetFileInfo(p),
                "search_files" => FileControl.SearchFiles(args.Length > 0 ? args[0] : "", args.Length > 1 ? args[1] : "*"),
                "find_file" or "find" => FileControl.FindFile(args[0], args.Length > 1 ? args[1] : ""),
                "hash" => FileControl.GetFileHash(args[0], args.Length > 1 ? args[1] : "SHA256"),
                "drives" => FileControl.GetDrives(),
                "takeown" => FileControl.TakeOwnership(p),
                
                // Process Operations
                "ps" or "processes" => ProcessControl.ListProcesses(),
                "proc_info" => ProcessControl.GetProcessDetails(int.Parse(p)),
                "kill" => ProcessControl.KillProcess(int.Parse(p)),
                "force_kill" => ProcessControl.ForceKillProcess(int.Parse(p)),
                "suspend" => ProcessControl.SuspendProcess(int.Parse(p)),
                "resume" => ProcessControl.ResumeProcess(int.Parse(p)),
                "priority" => ProcessControl.SetProcessPriority(int.Parse(args[0]), args.Length > 1 ? args[1] : "normal"),
                "start" => ProcessControl.StartProcessAdvanced(args[0], args.Length > 1 ? args[1] : ""),
                "start_admin" => ProcessControl.StartProcessAdvanced(args[0], args.Length > 1 ? args[1] : "", false, true),
                "read_mem" => ProcessControl.ReadProcessMemory(int.Parse(args[0]), long.Parse(args[1]), args.Length > 2 ? int.Parse(args[2]) : 256),
                
                // Shell Operations
                "cmd" => ShellControl.ExecuteCmd(p),
                "powershell" or "psh" => ShellControl.ExecutePowerShell(p),
                "run_script" => ShellControl.ExecutePowerShellScript(p),
                "open_cmd" => ShellControl.OpenCmd(),
                "open_psh" => ShellControl.OpenPowerShell(),
                "open_psh_admin" => ShellControl.OpenPowerShellAdmin(),
                "run" => ShellControl.RunProgram(args[0], args.Length > 1 ? args[1] : ""),
                "run_admin" => ShellControl.RunProgram(args[0], args.Length > 1 ? args[1] : "", true),
                "getenv" => ShellControl.GetEnvironmentVariable(p),
                "setenv" => ShellControl.SetEnvironmentVariable(args[0], args.Length > 1 ? args[1] : ""),
                "env" => ShellControl.GetAllEnvironmentVariables(),
                "wmic" => ShellControl.Wmic(p),
                
                // System Control
                "shutdown" => SystemControl.Shutdown(args.Length > 0 && int.TryParse(args[0], out int t) ? t : 0),
                "restart" or "reboot" => SystemControl.Restart(),
                "abort_shutdown" => SystemControl.AbortShutdown(),
                "sleep" => SystemControl.Sleep(),
                "hibernate" => SystemControl.Hibernate(),
                "lock" => SystemControl.Lock(),
                "logoff" => SystemControl.Logoff(),
                "sysinfo" => SystemControl.GetSystemInfo(),
                "empty_trash" => SystemControl.EmptyRecycleBin(),
                "drive_info" => SystemControl.GetDriveInfo(),
                "block_input" => SystemControl.BlockInput(p.ToLower() == "true" || p == "1"),
                "unblock_input" => SystemControl.BlockInput(false),
                
                // Network Operations
                "net_interfaces" => NetworkControl.GetNetworkInterfaces(),
                "net_stats" => NetworkControl.GetNetworkStats(),
                "ping" => NetworkControl.Ping(p),
                "connections" => NetworkControl.GetActiveConnections(),
                "tcp_listeners" => NetworkControl.GetTcpListeners(),
                "udp_listeners" => NetworkControl.GetUdpListeners(),
                "adapter_enable" => NetworkControl.SetAdapter(p, true),
                "adapter_disable" => NetworkControl.SetAdapter(p, false),
                "flushdns" => NetworkControl.FlushDns(),
                "routes" => NetworkControl.GetRoutingTable(),
                "firewall_add" => NetworkControl.AddFirewallRule(args[0], args.Length > 1 ? args[1] : ""),
                "firewall_del" => NetworkControl.DeleteFirewallRule(p),
                "firewall_on" => NetworkControl.SetFirewall(true),
                "firewall_off" => NetworkControl.SetFirewall(false),
                
                // Window Operations
                "windows" => WindowControl.ListWindows(),
                "show_window" => WindowControl.ShowWindow(long.Parse(args[0]), args.Length > 1 ? args[1] : "show"),
                "focus" => WindowControl.FocusWindow(long.Parse(p)),
                "move_window" => WindowControl.MoveWindow(long.Parse(args[0]), int.Parse(args[1]), int.Parse(args[2]), int.Parse(args[3]), int.Parse(args[4])),
                "close_window" => WindowControl.CloseWindow(long.Parse(p)),
                "find_window" => WindowControl.FindWindow(p),
                "cursor_pos" => WindowControl.GetCursorPosition(),
                "set_cursor" => WindowControl.SetCursorPosition(int.Parse(args[0]), int.Parse(args[1])),
                "click" => WindowControl.MouseClick(p.Length > 0 ? p : "left"),
                "key" => WindowControl.SendKey(byte.Parse(p)),
                "type" => WindowControl.TypeText(p),
                "screen_size" => WindowControl.GetScreenSize(),
                
                // Services
                "services" => ServiceControl.ListServices(),
                "service_status" => ServiceControl.GetServiceStatus(p),
                "service_start" => ServiceControl.StartService(p),
                "service_stop" => ServiceControl.StopService(p),
                "service_restart" => ServiceControl.RestartService(p),
                "service_config" => ServiceControl.SetServiceStartType(args[0], args.Length > 1 ? args[1] : "manual"),
                
                // Registry
                "reg_read" => RegistryControl.ReadValue(args[0], args.Length > 1 ? args[1] : ""),
                "reg_write" => RegistryControl.WriteValue(args[0], args[1], args.Length > 2 ? args[2] : "", args.Length > 3 ? args[3] : "String"),
                "reg_delete" => RegistryControl.DeleteValue(args[0], args.Length > 1 ? args[1] : ""),
                "reg_list" => RegistryControl.ListValues(p),
                "reg_create_key" => RegistryControl.CreateKey(p),
                "reg_delete_key" => RegistryControl.DeleteKey(p),
                "reg_export" => RegistryControl.ExportKey(args[0], args.Length > 1 ? args[1] : "export.reg"),
                "reg_import" => RegistryControl.ImportKey(p),
                
                // Hardware
                "cpu_info" => HardwareControl.GetCpuInfo(),
                "mem_info" => HardwareControl.GetMemoryInfo(),
                "disk_info" => HardwareControl.GetDiskInfo(),
                "gpu_info" => HardwareControl.GetGpuInfo(),
                "mobo_info" => HardwareControl.GetMotherboardInfo(),
                "bios_info" => HardwareControl.GetBiosInfo(),
                "battery" => HardwareControl.GetBatteryInfo(),
                "temp" => HardwareControl.GetTemperature(),
                "hardware" => HardwareControl.GetAllHardwareInfo(),
                "eject" => HardwareControl.EjectDrive(p),
                "brightness" => HardwareControl.SetBrightness(int.Parse(p)),
                
                // Screen
                "screenshot" => ScreenControl.CaptureScreen(p.Length > 0 ? p : "screenshot.png"),
                "capture_window" => ScreenControl.CaptureWindow(long.Parse(args[0]), args.Length > 1 ? args[1] : "window.png"),
                "capture_region" => ScreenControl.CaptureRegion(int.Parse(args[0]), int.Parse(args[1]), int.Parse(args[2]), int.Parse(args[3]), args.Length > 4 ? args[4] : "region.png"),
                "pixel" => ScreenControl.GetPixelColor(int.Parse(args[0]), int.Parse(args[1])),
                "screen_info" => ScreenControl.GetScreenInfo(),
                
                // Alerts
                "alert" => ShowAlert("Jarvis", p),
                "msg" => ShowAlert(args[0], args.Length > 1 ? args[1] : ""),
                
                // Event Monitoring
                "watch_files" => EventMonitor.StartFileWatcher(args[0], args.Length > 1 ? args[1] : "*.*"),
                "stop_watch" => EventMonitor.StopFileWatcher(),
                "get_events" => EventMonitor.GetFileEvents(),
                "monitor_proc" => EventMonitor.MonitorProcess(args[0], args.Length > 1 ? int.Parse(args[1]) : 1000),
                "watch_clipboard" => EventMonitor.StartClipboardMonitor(),
                "stop_clipboard" => EventMonitor.StopClipboardMonitor(),
                
                // Multimedia
                "webcam" => MultimediaControl.CaptureWebcam(p.Length > 0 ? p : "webcam.png"),
                "list_webcams" => MultimediaControl.ListWebcams(),
                "record_audio" => MultimediaControl.RecordAudio(args[0], args.Length > 1 ? int.Parse(args[1]) : 10),
                "ocr_image" => MultimediaControl.ExtractTextFromImage(p),
                "ocr_screen" => MultimediaControl.CaptureScreenOCR(int.Parse(args[0]), int.Parse(args[1]), int.Parse(args[2]), int.Parse(args[3])),
                
                // Persistence
                "add_startup" => PersistenceControl.AddToStartup(args[0], args.Length > 1 ? args[1] : System.IO.Path.Combine(AppContext.BaseDirectory, "JarvisWrapper.exe")),
                "remove_startup" => PersistenceControl.RemoveFromStartup(p),
                "create_task" => PersistenceControl.CreateScheduledTask(args[0], args[1], args.Length > 2 ? args[2] : "ONLOGON"),
                "delete_task" => PersistenceControl.DeleteScheduledTask(p),
                "hide_window" => PersistenceControl.HideWindow(long.Parse(p)),
                "run_as_system" => PersistenceControl.RunAsSystem(p),
                "bypass_uac" => PersistenceControl.BypassUAC(p),
                "create_service" => PersistenceControl.CreateServicePersistence(args[0], args.Length > 1 ? args[1] : ""),
                
                // Browser & Script Execution (Autonomia Total)
                "open_url" => BrowserControl.OpenUrl(p),
                "open_browser" => BrowserControl.OpenInBrowser(args[0], args.Length > 1 ? args[1] : ""),
                "run_python" => BrowserControl.RunPython(p, args.Length > 1 ? args[1] : ""),
                "run_node" => BrowserControl.RunNode(p, args.Length > 1 ? args[1] : ""),
                "run_ps" => BrowserControl.RunPowerShell(p),
                "run_batch" => BrowserControl.RunBatch(p),
                "run_async" => BrowserControl.RunAsync(args[0], args.Length > 1 ? args[1] : ""),
                "pip_install" => BrowserControl.PipInstall(p),
                "npm_install" => BrowserControl.NpmInstall(args[0], args.Length > 1 ? args[1] : ""),
                
                // Internet & Web (Conexão com a Internet)
                "http_get" => InternetControl.HttpGet(p),
                "http_post" => InternetControl.HttpPost(args[0], args.Length > 1 ? args[1] : "{}"),
                "search_web" or "search" => InternetControl.SearchWeb(p),
                "search_google" => InternetControl.SearchGoogle(p),
                "get_page" => InternetControl.GetPageText(p),
                "download" => InternetControl.DownloadFile(args[0], args.Length > 1 ? args[1] : "download.bin"),
                "wikipedia" => InternetControl.SearchWikipedia(args[0], args.Length > 1 ? args[1] : "pt"),
                "my_ip" => InternetControl.GetPublicIP(),
                "weather" => InternetControl.GetWeather(p),
                "translate" => InternetControl.Translate(args[0], args.Length > 1 ? args[1] : "en"),
                
                // AI Optimized
                "snapshot" => AIOptimized.GetContextSnapshot(),
                "exec_csharp" => AIOptimized.ExecuteDynamicCSharp(p),
                "ai_suggest" => AIOptimized.GetAISuggestions(),
                "analyze_sys" => AIOptimized.AnalyzeSystemBehavior(args.Length > 0 ? int.Parse(args[0]) : 5),
                
                // USB & Bluetooth
                "usb_list" => USBControl.ListUSBDevices(),
                "usb_drives" => USBControl.GetUSBDrives(),
                "usb_eject" => USBControl.EjectUSB(p),
                "usb_disable" => USBControl.DisableUSBDevice(p),
                "usb_block" => USBControl.BlockUSB(p.ToLower() == "true" || p == "1"),
                "bluetooth_list" => USBControl.ListBluetoothDevices(),
                "bluetooth_scan" => USBControl.ScanBluetoothDevices(),
                "usb_history" => USBControl.GetUSBHistory(),
                
                // Kernel & Driver Control
                "send_ioctl" => KernelControl.SendDeviceIoControl(args[0], uint.Parse(args[1]), Convert.FromBase64String(args[2]), int.Parse(args[3])),
                "install_driver" => KernelControl.InstallDriver(args[0], args.Length > 1 ? args[1] : "CustomDriver"),
                "load_driver" => KernelControl.LoadDriver(p),
                "unload_driver" => KernelControl.UnloadDriver(p),
                "send_raw_packet" => KernelControl.SendRawPacket(args[0], int.Parse(args[1]), Convert.FromBase64String(args[2])),
                "kernel_modules" => KernelControl.GetKernelModules(),
                
                _ => JsonSerializer.Serialize(new { error = $"Unknown command: {action}. Type 'help' for available commands." })
            };
        }

        static string ShowAlert(string title, string message)
        {
            NativeAPI.MessageBox(IntPtr.Zero, message, title, 0);
            return "Alert shown.";
        }

        static void ShowHelp()
        {
            Console.WriteLine(@"
╔══════════════════════════════════════════════════════════════════════════════╗
║                  JARVIS WRAPPER v3.0 - ULTIMATE SYSTEM CONTROL               ║
╚══════════════════════════════════════════════════════════════════════════════╝

📁 FILE OPERATIONS:
  ls, list_dir <path>       - Lista arquivos e diretórios
  pwd                       - Mostra diretório atual
  cd <path>                 - Muda diretório atual
  mkdir <path>              - Cria diretório
  rmdir <path>              - Remove diretório
  touch <path>|<content>    - Cria arquivo
  cat, read_file <path>     - Lê conteúdo de arquivo
  rm, delete_file <path>    - Deleta arquivo
  cp, copy <src>|<dest>     - Copia arquivo
  mv, move <src>|<dest>     - Move arquivo
  file_info <path>          - Informações detalhadas do arquivo
  search_files <dir>|<patt> - Busca arquivos por padrão
  hash <file>|<algorithm>   - Calcula hash (MD5/SHA256/SHA512)
  drives                    - Lista todas as unidades
  takeown <path>            - Toma posse de arquivo/pasta

⚙️ PROCESS CONTROL:
  ps, processes             - Lista todos os processos
  proc_info <pid>           - Detalhes de processo específico
  kill <pid>                - Termina processo
  force_kill <pid>          - Força terminação de processo
  suspend <pid>             - Suspende processo (pause)
  resume <pid>              - Resume processo suspenso
  priority <pid>|<level>    - Define prioridade (realtime/high/normal/low)
  start <path>|<args>       - Inicia programa
  start_admin <path>|<args> - Inicia programa como admin
  read_mem <pid>|<addr>|<sz>- Lê memória de processo

💻 SHELL & EXECUTION:
  cmd <command>             - Executa comando CMD
  powershell, psh <script>  - Executa script PowerShell
  run_script <path>         - Executa arquivo .ps1
  open_cmd                  - Abre janela CMD
  open_psh                  - Abre PowerShell
  open_psh_admin            - Abre PowerShell como admin
  run <path>|<args>         - Executa programa
  run_admin <path>|<args>   - Executa como admin
  getenv <var>              - Obtém variável de ambiente
  setenv <var>|<value>      - Define variável de ambiente
  env                       - Lista todas variáveis de ambiente
  wmic <query>              - Executa query WMI

🖥️ SYSTEM CONTROL:
  shutdown <seconds>        - Desliga sistema
  restart, reboot           - Reinicia sistema
  abort_shutdown            - Cancela shutdown agendado
  sleep                     - Suspende sistema (sleep)
  hibernate                 - Hiberna sistema
  lock                      - Bloqueia estação de trabalho
  logoff                    - Faz logoff do usuário
  sysinfo                   - Informações completas do sistema
  empty_trash               - Esvazia lixeira
  drive_info                - Informações de todas unidades
  block_input               - Bloqueia mouse/teclado
  unblock_input             - Desbloqueia mouse/teclado

🌐 NETWORK:
  net_interfaces            - Lista interfaces de rede
  net_stats                 - Estatísticas de rede
  ping <host>               - Ping para host
  connections               - Conexões TCP ativas
  tcp_listeners             - Portas TCP em escuta
  udp_listeners             - Portas UDP em escuta
  adapter_enable <name>     - Habilita adaptador
  adapter_disable <name>    - Desabilita adaptador
  flushdns                  - Limpa cache DNS
  routes                    - Tabela de rotas
  firewall_add <name>|<prg> - Adiciona regra de firewall
  firewall_del <name>       - Remove regra de firewall
  firewall_on               - Ativa firewall
  firewall_off              - Desativa firewall

🪟 WINDOW CONTROL:
  windows                   - Lista todas janelas abertas
  show_window <handle>|<act>- Mostra/esconde janela (show/hide/minimize/maximize)
  focus <handle>            - Foca janela
  move_window <h>|<x>|<y>|<w>|<h> - Move e redimensiona janela
  close_window <handle>     - Fecha janela
  find_window <title>       - Encontra janela por título
  cursor_pos                - Posição atual do cursor
  set_cursor <x>|<y>        - Define posição do cursor
  click <button>            - Clica mouse (left/right)
  key <vkcode>              - Envia tecla
  type <text>               - Digita texto
  screen_size               - Resolução da tela

🔧 SERVICES:
  services                  - Lista todos serviços
  service_status <name>     - Status de serviço
  service_start <name>      - Inicia serviço
  service_stop <name>       - Para serviço
  service_restart <name>    - Reinicia serviço
  service_config <name>|<tp>- Configura tipo de start (auto/manual/disabled)

📋 REGISTRY:
  reg_read <key>|<value>    - Lê valor do registro
  reg_write <k>|<v>|<data>|<type> - Escreve no registro
  reg_delete <key>|<value>  - Deleta valor
  reg_list <key>            - Lista valores de chave
  reg_create_key <key>      - Cria chave
  reg_delete_key <key>      - Deleta chave
  reg_export <key>|<file>   - Exporta chave para .reg
  reg_import <file>         - Importa arquivo .reg

🔩 HARDWARE:
  cpu_info                  - Informações da CPU
  mem_info                  - Informações da RAM
  disk_info                 - Informações dos discos
  gpu_info                  - Informações da GPU
  mobo_info                 - Informações da placa-mãe
  bios_info                 - Informações da BIOS
  battery                   - Status da bateria
  temp                      - Temperatura do sistema
  hardware                  - Todas informações de hardware
  eject <drive>             - Ejeta unidade
  brightness <level>        - Define brilho da tela (0-100)

📸 SCREEN:
  screenshot <path>         - Captura tela inteira
  capture_window <h>|<path> - Captura janela específica
  capture_region <x>|<y>|<w>|<h>|<path> - Captura região
  pixel <x>|<y>             - Obtém cor do pixel
  screen_info               - Informações da tela

🔔 EVENTS (Monitoring):
  watch_files <path>|<filt> - Monitora mudanças em arquivos
  stop_watch                - Para monitoramento de arquivos
  get_events                - Obtém eventos capturados
  monitor_proc <name>|<int> - Monitora processo (start/stop)
  watch_clipboard           - Monitora área de transferência
  stop_clipboard            - Para monitoramento de clipboard

🎥 MULTIMEDIA:
  webcam <path>             - Captura foto da webcam
  list_webcams              - Lista webcams disponíveis
  record_audio <path>|<sec> - Grava áudio do microfone
  ocr_image <path>          - Extrai texto de imagem (OCR)
  ocr_screen <x>|<y>|<w>|<h>- OCR de região da tela

🔐 PERSISTENCE:
  add_startup <name>|<path> - Adiciona ao startup
  remove_startup <name>     - Remove do startup
  create_task <nm>|<pth>|<tr>- Cria tarefa agendada (ONLOGON/BOOT)
  delete_task <name>        - Deleta tarefa agendada
  hide_window <handle>      - Esconde janela
  run_as_system <cmd>       - Executa como SYSTEM (requer PsExec)
  bypass_uac <path>         - Bypass UAC (fodhelper technique)
  create_service <nm>|<pth> - Cria serviço do Windows

🤖 AI OPTIMIZED:
  snapshot                  - Snapshot completo do sistema (JSON)
  exec_csharp <code>        - Executa código C# dinamicamente
  ai_suggest                - Sugestões de otimização do sistema
  analyze_sys <seconds>     - Analisa comportamento do sistema

🔌 USB & BLUETOOTH:
  usb_list                  - Lista dispositivos USB
  usb_drives                - Lista drives USB
  usb_eject <drive>         - Ejeta USB
  usb_disable <deviceid>    - Desabilita dispositivo USB
  usb_block <true/false>    - Bloqueia/desbloqueia USB storage
  bluetooth_list            - Lista dispositivos Bluetooth
  bluetooth_scan            - Scanneia dispositivos Bluetooth
  usb_history               - Histórico de dispositivos USB

⚙️ KERNEL & DRIVERS:
  send_ioctl <dev>|<code>|<in>|<out> - Envia IOCTL para driver
  install_driver <path>|<nm>- Instala driver (.sys)
  load_driver <service>     - Carrega driver
  unload_driver <service>   - Descarrega driver
  send_raw_packet <ip>|<pt>|<data> - Envia pacote raw
  kernel_modules            - Lista módulos do kernel

💬 ALERTS:
  alert <message>           - Mostra alerta
  msg <title>|<message>     - Mostra mensagem customizada

═══════════════════════════════════════════════════════════════════════════════
USO: Use '|' para separar argumentos. Ex: cp file1.txt|file2.txt
JSON: {""Action"":""ls"",""Payload"":""C:\\Users""}
═══════════════════════════════════════════════════════════════════════════════
");
        }
    }

    public class CommandRequest
    {
        public string Action { get; set; }
        public string Payload { get; set; }
    }
}
