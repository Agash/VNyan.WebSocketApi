# Changelog

## 0.1.0-dev1, 2027-01-01

### Added

- The WebSocket API plugin for VNyan 1.7.5 and newer: parameters, dictionaries, triggers, blend shapes, the avatar, bones,
  Spout2 cameras, VNyanNet and the AudioLink theme over JSON-RPC 2.0, with a pairing token.
- **Allow other computers** in the plugin's window, for VNyan on another computer. It is off unless turned on, and wrong
  pairing tokens are limited.
- `VNyan.Client`: the plugin's client, `VNyanActionSender` for VNyan's Rest API and `VNyanMessageSender` for its
  WebSocket receiver.
- `VNyan.Client.DependencyInjection`: `AddVNyanClient`.
