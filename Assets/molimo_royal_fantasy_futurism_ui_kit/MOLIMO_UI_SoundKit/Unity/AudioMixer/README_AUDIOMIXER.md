# AudioMixer — Criação no Unity 6.5 Editor

Os ficheiros `.mixer` são recursos binários proprietários criados pelo Unity Editor e não podem ser gerados fora da Unity.

Para criar o mixer oficial:
1. Clique com o botão direito nesta pasta no Project Window da Unity 6.5 → **Create > Audio Mixer** e nomeie `Molimo_AudioMixer`.
2. Crie os subgrupos de **Master**: `Music`, `SFX` e `UI`.
3. Exponha o parâmetro **Volume** de `Master` como `MasterVolume` e o de `UI` como `UIVolume`.
4. Ligue o grupo `UI` ao campo `Ui Mixer Group` do `UIAudioManager`.
