# MS45.1.1bt Flasher Fork v1.4.0

By XNORNeko.
- A modified version/fork of Terraphantm's MS45-Flasher (https://github.com/terraphantm/MS45-Flasher). It uses EdiabasLib by uholeschak (https://github.com/uholeschak/ediabaslib). 
Thank you so much Terraphantm and uholeschak for all of the source code, it has helped immensely in this project.

Supported DMEs:
- MS45.0
- MS45.1

# Prerequisites
These carry over from the original, with some minor changes:
- Requires .NET Framework 4.5.2 or newer.

- Any INPA compatible K+DCAN cable. Please set your cable latency timer to 1ms, and NEVER flash with a cheap cable, it CAN brick your DME. If your cable has an ATmega162 chip, I recommend updating it with the EdiabasLib firmware: (https://www.sfbmwcoding.com/files/flashing_compatible_cable_ediabaslib.pdf).

- An Ediabas installation in the default folder (C:\Ediabas) with E46, E60, E65, E83 or E85 daten files.

Don't have Ediabas? Then you only need MS450DS0.prg. Put it in a folder of your choice, and in the .config file set `ecuPath` to that folder and `defaultSGBD` to `MS450DS0.prg`. Do NOT use 10MDS45.prg, it cannot read the DME or its fault codes. EdiabasLib.dll is included in the release- Keep it in the same folder as the .exe.

# The Flasher Itself

I tried my best to keep the same layout as the original flasher- I really like Terraphantm's layout, and only wanted to add onto it.

**Identify and flash**

![Flash page](Reference%20Photos/v1.4.0%20Main%20Identify%20Screen.png)

**Fault codes**

![Fault Codes page](Reference%20Photos/v1.4.0%20Main%20Fault%20Code%20Readout%20Screen.png)

**Adaptations**

![Adaptations page](Reference%20Photos/v1.4.0%20Main%20Adaptation%20Screen.png)

# Changes
- New name. I have been building custom MS45.1 software: MS45.1X.1bt (not affiliated with the MS4x wiki); this flasher was built to help support my custom software (and add some helpful features to the original).

- Ability to recognize the program/tune and verify they work together. Will warn you if they do not match!

- Warns if your cable is not set to 1ms.

- Fast Write: skips the empty parts of the file and waits less between blocks, so flashing takes a little less time. It is on by default. If you have trouble flashing, turn it off (Options> Fast Write), and the flasher writes exactly like the original.

- Ability to swap COM ports directly in the flasher.

- Ability to read fault codes directly in the flasher, and can export them to a text file for saving (File> Save Fault Report). Clicking a fault code shows the freeze-frame data associated with it.

- Ability to clear adaptations directly in the flasher.

- Ability to correct the safety monitor checksum on tunes (0044570LO00S, used with program 0044570LO02S). For other versions, the flasher asks you to confirm before flashing.

- Fixed a crash that could rarely happen after the flash was already erased.

- Fixed the random "Security access denied" that could happen before reading or flashing. The DME cannot handle some of the login numbers, so the flasher now picks another one.

- Updates DME Identify status after flashing.

# How to use it
1. Connect a battery charger. Ignition on, engine off.
2. Pick your COM port and click Identify DME.
3. Tick Full Binary and click Read DME. Keep both files (External Flash and MPC), they are your backup! Do not modify the backup files- they are purely there to recover the DME back to stock quickly. Make a copy of them for modifying.
4. Load your modified file(s). For a full flash (program), load the MPC file too.
5. For a Full Flash: Flash Program, then Flash Tune. If you only changed the tune file, Flash Tune is enough.

Do not start the engine between Flash Program and Flash Tune.

# Acknowledgements
Serious thanks to Terraphantm, and further Hassmaschine! 
Without MS45-Flasher, none of my work on this flasher would have been possible. This was my first real experience working on a release program, and it has taught me so much about working on code- and with DMEs in general.

# License
This application is still under The GNU General Public License v3.0. Check the LICENSE file for details.

# Disclaimer
This program is inherently invasive, and can render your DME unbootable and your car undriveable. Care must be taken when using this application. In no respect shall the authors or contributors incur any liability for any damages, including, but not limited to, direct, indirect, special, or consequential damages arising out of, resulting from, or in any way connected to the use of the application, whether or not based upon warranty, contract, tort, or otherwise; whether or not injury was sustained by persons or property or otherwise; and whether or not loss was sustained from, or arose out of, the results of, the item, or any services that may be provided by the authors and contributors.

