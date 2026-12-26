# Windows Tsubasa preview

Use the Windows WPF build with a normal Xray or sing-box installation. Install the Windows CLI from https://github.com/AFK-in-RL/yamabiko as bin/yamabiko/yamabiko.exe. No Tsubasa binaries are redistributed here. The server needs tsubasa-tun with streams support (https://github.com/AFK-in-RL/tsubasa).

Disable TUN. Import a link from the clipboard and select it as the primary server.

    tsubasa://PASSWORD@example.org:15300?transport=udp&obfs=tls#Home

URL-encode the password and label. Only UDP transport and obfs=none or tls are supported. The bridge uses loopback SOCKS5 and enables FEC and TCP streams. For changed settings reimport the link. TUN, groups, chains, additional routing outbounds, speed tests and a dedicated editor are outside this preview.

Build with .NET 10 using `dotnet build v2rayN/v2rayN.Windows -c Release`.
