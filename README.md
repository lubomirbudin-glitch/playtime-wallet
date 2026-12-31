# Playtime Wallet

**English** · [Česky](README.cs.md)

A Windows program where children earn minutes for games and videos by learning.
**[Website with all lessons to try (in Czech)](https://lubomirbudin-glitch.github.io/playtime-wallet/)**

![The guide, a small robot in a blue hoodie, greets the child in Czech](docs/uvod.png)

> **The program, the lessons and the rest of the documentation are in Czech only for now.** The lessons are made for
> children around 8 to 10. The Czech name is *Časová peněženka*, "time wallet".

## How it works

- **Learning adds minutes.** A lesson has 10 questions. Eight correct answers earn 5 minutes. Selected learning programs and websites earn minutes too.
- **Entertainment spends them.** Games, videos and any program or website the wallet does not know cost minutes. When the minutes run out, the game is minimised and the web page is closed.
- **Parents decide.** Behind a PIN they can add or remove minutes, pause the counting and mark a program or website as free. Rates, daily limits and bedtime are set in a text file.
- **A guide helps.** It explains what is happening on the computer and leaves the decision to the child. It can be turned off.

Twelve lesson sets are included: maths, Czech, English, nature and the world, logic, computers, space, history, money,
the internet, e-mail and passwords, and critical thinking.

## Install

You need Windows with .NET Framework 4 and a separate Windows account for the child, without administrator rights.
The parent account must have a password.

1. Download this repository (**Code > Download ZIP**) and extract all of it.
2. In the parent account, run `INSTALOVAT.bat`, choose the child's account and set a PIN.
3. Sign in to the child's account. A small counter appears in the bottom right corner within a minute.

The installer asks for administrator rights and compiles the program from this source code on your computer.
`ODINSTALOVAT.bat` removes the program together with its balance and settings.

## Privacy

The program sends nothing over the internet. The balance, the daily overview and the lesson history stay on the computer.
A parent can turn the lesson history into a text for publishing, sees exactly what is in it, and sends it themselves.

## Limits

- This is an early version. So far it has been used on one computer only, so expect rough edges.
- It does not replace an agreement with your child. Anyone who starts the computer from another drive gets around it.
- A window that is completely covered is not counted, even if it is playing sound.

## Contribute

- **A lesson** is a plain text file, so you do not need to program. We will accept it once at least one child has completed it. **We are not taking lessons from others yet, so please do not send any child's record.** Records will be accepted privately, and only a short summary without the child's own words will be public.
- **A translation** would help a lot. Please open an issue first, because the texts are still part of the code.
- **A security problem** or a way around the wallet: please do not post it publicly, see [SECURITY.md](SECURITY.md).

Every change goes through a pull request and is approved by the maintainer. The rules are in
[CONTRIBUTING.md](CONTRIBUTING.md) and the lesson format is in [docs/VYUKA.md](docs/VYUKA.md), both in Czech.

## License

| What | License |
|---|---|
| the program | [GNU AGPL 3.0](LICENSE), version 3 only |
| lessons in `ulohy`, `vyuky` and `docs/vzor` | [CC BY-SA 4.0](LICENSES/CC-BY-SA-4.0.txt) |
| pictures of the guide in `pruvodce/obrazky` and `docs/uvod.png` | you may share them unchanged as part of Playtime Wallet, not otherwise |

Copyright © 2026 the Playtime Wallet authors. The program comes with no warranty.
