<p align="center">
	<img src="WalkThisWay/Assets/StoreLogo.png" alt="Walk This Way logo" height="100">
</p>

# Walk This Way

A [PowerToys Command Palette](https://learn.microsoft.com/windows/powertoys/command-palette/) extension for quickly switching between open windows. Walk This Way provides both a searchable window list and a dock band that displays all open applications for one-click switching.

## Features

- **Window Search**: Search across all open windows by title or process name with fuzzy matching

![alt text](https://github.com/user-attachments/assets/a8c8d92c-1d58-4c1b-a498-9bf323c425bd)

- **Dock Band**: Pin a band to the Command Palette dock showing all open applications

![alt text](https://github.com/user-attachments/assets/6d609422-deaa-47a7-a9f6-6c98f202fbbb)

- **Switch Windows**: Instantly switch to any open window
- **Multiple virtual desktops**: Opt in under extension settings to bring a selected window here, choose the default action, and optionally show a desktop name or wallpaper icon badge. Enter performs the default action; Ctrl+Enter performs the other. The move and wallpaper actions are experimental and limited to Windows 11 builds 26100 and 26300; other builds report that moving is unsupported and use name badges.

- **Close Windows**: Close windows directly from the palette
- **End Task**: Terminate unresponsive processes

![alt text](https://github.com/user-attachments/assets/440c473f-7e2a-4f99-a123-b0d7808fd490)

The bring-to-desktop action logs its outcomes and errors to `desktop-move.log`
in the extension package's LocalState directory. The log does not intentionally
record window titles; check it for personal information before sharing.
If a wallpaper is unavailable, its badge falls back to the desktop name.

## Contributing

See [Contributing](CONTRIBUTING.md) for setup, build commands, and how to submit
changes. Everyone participating should follow our [Code of Conduct](CODE_OF_CONDUCT.md).

## Privacy and Security

Window search runs locally. Read the [Privacy Policy](PRIVACY_POLICY.md) for
details about window data and settings, and use the [Security Policy](SECURITY.md)
to report vulnerabilities privately.

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.
