# MOLIMO — A LUZ ETERNA: Controlos de Gamepad

**Perfis Suportados:** Xbox Series/One, DualSense/DualShock (PlayStation), Nintendo Pro & Gamepads Genéricos via `UnityEngine.InputSystem`.

---

## 1. Navegação Global de UI (`UI` Action Map)

| Ação | Xbox | PlayStation | Função |
| :--- | :---: | :---: | :--- |
| **Navegar** | `D-Pad` / `Left Stick` | `D-Pad` / `Left Stick` | Move seleção entre botões, slots, inventário e abas |
| **Confirmar** | `A` | `✕` (Cruz) | Ativa botão focado, seleciona Save Slot ou equipa item |
| **Cancelar / Voltar** | `B` | `○` (Círculo) | Fecha modais, sai de submenus ou regressa ao menu anterior |
| **Ação Secundária / Apagar** | `X` | `□` (Quadrado) | Apaga caráter no Teclado Virtual ou executa ação contextual |
| **Ação Terciária / Habilidade** | `Y` | `△` (Triângulo) | No Mapa: Centra em Kim (`CenterOnKim`). No Teclado Virtual: Espaço |
| **Separador Anterior / Seguinte** | `LB` / `RB` | `L1` / `R1` | Alterna categorias em Settings ou ciclo de marcadores no World Map |
| **Zoom Contínuo (Mapa)** | `LT` / `RT` | `L2` / `R2` | Afasta (`LT/L2`) ou aproxima (`RT/R2`) a cartografia do reino |
| **Pausa** | `Start / Menu` | `Options` | Abre ou fecha o `Molimo_PauseMenu` |

---

## 2. Registo de Jogador & Teclado Virtual (`MolimoVirtualKeyboardInput`)

- `D-Pad` / `Left Stick`: Move o cursor entre as teclas `Q–P`, `A–L`, `Z–M`, `-`, `ENT` e botões `CONFIRM`, `DELETE`, `CANCEL`.
- `A` / `✕`: Insere a letra selecionada ou confirma `ENT`.
- `X` / `□`: Apaga o último caráter sem perder o foco atual.
- `B` / `○`: Sai do ecrã de registo para os Save Slots.
- `Start`: Submete o nome se válido (1–16 caracteres).

---

## 3. Gestão de Foco com Modais & Transições

- Ao abrir `MolimoConfirmationModal` (Quit, Overwrite Save, Compra/Uso), `MolimoUIInputController` guarda o último objeto focado e isola a navegação entre `CancelButton` e `ConfirmButton`.
- Ao fechar ou premir `B` / `○`, o foco regressa exatamente ao botão que abriu o modal.
- Durante transições **The Veins** (`MolimoTransitionCanvasController`), a navegação é bloqueada via `CanvasGroup` sem reproduzir qualquer áudio adicional.
