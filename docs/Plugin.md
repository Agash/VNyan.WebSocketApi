# The plugin

## How it works

- It listens on `127.0.0.1`, where nothing from outside the computer reaches it. With **Allow other computers** in its
  window it listens on every IPv4 address of the computer.
- After five wrong tokens an address has to wait a minute before the plugin listens to it again.
- An application has to present the pairing token before anything else. The token is made when the plugin runs for the
  first time and stays until you press **New pairing token**, which disconnects every application. VNyan keeps it with
  the other settings in `WebSocketApi.cfg` in its profile folder.
- The window never shows the token, because VNyan's windows can be on a stream. A button copies it.
- VNyan and Unity may be used on the main thread only. Requests wait for VNyan's next frame and are answered in the order
  they came.
- VNyan reports triggers and VNyanNet to plugins, and nothing else. Watched parameters are compared in every frame, and
  the avatar ten times a second, both only while an application asks for them.
- JSON has no form for numbers such as NaN. They are sent as 0.
- It is one DLL. Its file version is the version it reports to an application that pairs, so an installed plugin can be
  checked without VNyan running.

## What is left out

Pendulum chains, render effects and the callbacks for processing blend shapes need an answer within the frame, which a
WebSocket cannot give. AudioLink's audio data is new in every frame. VNyan's windows, settings and file dialogs belong to
the user.

Loading avatars and worlds, animations, poses from files, props and throwing things are not in VNyan's plugin interface.
They are nodes, which a trigger reaches.

## Building it

The plugin compiles against VNyan's own assemblies, which may not be passed on, so it builds only where VNyan is
installed. It is not part of the solution, and CI builds and tests everything else.

```powershell
./build/package-plugin.ps1 -Install   # builds artifacts/Agash.VNyan.WebSocketApi.dll and copies it into VNyan
```

`-VNyanRoot` takes another folder than `C:\Program Files\VNyan`. VNyan loads plugins when it starts, so start it again
after replacing the DLL.

The version is the `Version` in `src/VNyan.WebSocketApi.Plugin/VNyan.WebSocketApi.Plugin.csproj`. Raise it with every
release, or nobody can tell an old plugin from a new one.

VNyan's interface is a .NET Standard 2.1 assembly since VNyan 1.7.5, and so is the plugin.

To try the API with a running VNyan:

```powershell
dotnet run samples/Smoke/Smoke.cs -- <token>
```
