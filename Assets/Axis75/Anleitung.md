# AXIS 75 für Unity 6

Ein menschliches Basismodell mit einem gewichteten Mesh, einem Unity-Humanoid-Avatar und einer prozeduralen C#-Steuerung. Die Körpergröße in der T-Pose beträgt rund 1,81 m. Einheiten sind Meter. Die Figur schaut in Unity entlang +Z, +Y zeigt nach oben. Der Ursprung liegt zwischen den Füßen.

## Direkt ausprobieren

1. Importiere das vollständige Sengine-Paket über **Assets → Import Package → Custom Package**. Lass alle fünf Ordner unter `Assets/Axis75*` ausgewählt. Sichere zuerst eigene Änderungen in diesen Ordnern.
2. Die Materialien nutzen den Built-in-Standard-Shader. Für URP oder HDRP wähle nach der Kompilierung **Tools → Axis 75 → Materialien an Render Pipeline anpassen**. Das Werkzeug ändert die Shader der mitgelieferten Materialien. Die HDRP-Demos verwenden im Einzelmodus eine eigene feste Belichtung. Stelle in eigenen Szenen Leuchten und Belichtung passend zu deinem Projekt ein.
3. Öffne `Assets/Axis75/Demo/Axis75_Demo.unity` und drücke **Play**. Im Menü kannst du zwischen den sieben Bewegungen und der T-Pose wechseln, das Skelett einblenden, die Zeit verlangsamen und die Kamera drehen.
4. Wähle **Freies Spiel** und gib dem Game-Fenster den Fokus. **WASD** bewegt die Figur relativ zur Kamera. **Umschalt links** lässt sie laufen, **Leertaste** springt, **C** senkt den Körper. Halte **E** zum Winken oder **Q** für den erhobenen Daumen.

Die Demo unterstützt die klassische Eingabe und das neue Input System über die Unity-Compiler-Symbole. Das Laufzeitmodul liest selbst keine Tasten. Es braucht keinen externen Rigging- oder GLB-Importer. Die Unity-Assets sind direkt im Paket enthalten.

## Welches Prefab passt ins Spiel?

| Aufgabe | Verwendung |
| --- | --- |
| Animation aus Spielzustand erzeugen | `Prefabs/Axis75_Procedural.prefab` mit `AxisRig` |
| Eigenen Humanoid-Controller verwenden | `Prefabs/Axis75_Humanoid.prefab` mit zugewiesenem Avatar. Eigenen Animator Controller eintragen |
| Eigene Spielfigur durch AXIS bewegen | Prozedurales Prefab zusammen mit `AxisRetarget` und dem eigenen Humanoid-Modell einsetzen |
| Vorberechnete Bewegungen abspielen | Die sieben `.anim`-Clips mit einem Generic Animator auf der AXIS-Hierarchie abspielen. Dafür `AxisRig` deaktivieren und einen Animator ohne Humanoid-Avatar verwenden |

## Einbau mit eigener Bewegung

Ziehe das prozedurale Prefab unter deinen Player und setze lokale Position und Rotation auf null. Lass die Skalierung gleichmäßig. Dein Bewegungscode verschiebt und dreht den Player. Übergib pro Frame den Betrag der **tatsächlichen horizontalen Geschwindigkeit** in m/s und drehe die Figur in Laufrichtung. Die Schritte sind für Vorwärtsbewegung ausgelegt.

```csharp
using Axis75;
using UnityEngine;

public sealed class PlayerPose : MonoBehaviour
{
    [SerializeField] AxisRig rig;
    [SerializeField] CharacterController motor;
    [SerializeField] Transform focus;

    void Update()
    {
        rig.speed = Vector3.ProjectOnPlane(motor.velocity, Vector3.up).magnitude;
        rig.lookAt = focus;
    }

    public void OnTakeoff() => rig.Jump();
    public void Wave(bool active) =>
        rig.gesture = active ? AxisRig.Gesture.Wave : AxisRig.Gesture.None;
}
```

`AxisRig` wertet die Pose standardmäßig in `LateUpdate` aus. Bei eigener Zeitschrittsteuerung setze `playAutomatically = false` und rufe `rig.Step(dt)` genau einmal nach der Bewegung auf. `Jump()` steuert die Körperpose für 0,8 s. Die Flugbahn übernimmt dein Motor. Der separat gebackene Jump-Clip enthält bereits eine vertikale Hüftbewegung.

**Ohne vorhandenen Controller** kannst du `AxisMotor` auf dem prozeduralen Prefab ergänzen. Unity fügt bei Bedarf eine CharacterController-Kapsel hinzu. Rufe aus deiner Eingabe in jedem `Update` die Methode `motor.Drive(worldDirection, sprint, jumpPressed, Time.deltaTime)` auf. Die Richtung liegt in Weltkoordinaten, ihre Länge steuert die Geschwindigkeit bis 1. Übergebe beim Springen den Tastendruck nur für einen Frame. `AxisMotor` übernimmt Drehung, Schwerkraft und Geschwindigkeit. Kombiniere ihn nicht mit einem zweiten Bewegungsskript auf derselben Kapsel. Die Hocke senkt die Pose, die Kollisionshöhe bleibt konstant.

## Eigene menschliche Figur

1. Prüfe im Importer deiner Figur, dass sie einen gültigen **Humanoid**-Avatar mit korrekter T-Pose hat. Nutze eine gemeinsame Player-Wurzel und ordne das AXIS-Prefab und das sichtbare Modell als getrennte Kinder mit identischer Ausrichtung an.
2. Markiere in der Szene das prozedurale AXIS-Objekt. Wähle **Tools → Axis 75 → Gewähltes Rig für Retargeting vorbereiten**. Das Werkzeug trägt `Model/Axis75Human.asset` als Quelle ein.
3. Ziehe den Animator der eigenen Figur ins Feld **Destination**. Halte den Animator aktiv, entferne konkurrierende Controller und schalte Root Motion am Ziel aus. **Hide Source** blendet das AXIS-Mesh im Spiel aus.
4. Teste Stand, Schritte, Winken und Greifen. Unity überträgt die Humanoid-Muskelwerte. Die 20 Hilfsgelenke werden nicht automatisch auf gleichnamige Zusatzknochen des Zielmodells übertragen. Abweichende Arm- und Beinlängen können andere Kontaktpunkte ergeben. Präzise Griffe auf einer anders proportionierten Figur erfordern gegebenenfalls Ziel-IK am Zielmodell.

## Steuerung und Grenzen

| Feld oder Methode | Wirkung |
| --- | --- |
| `speed` | 0 bis 5 m/s. Referenzgeschwindigkeiten für Walk und Run sind 1,4 und 3,8 m/s |
| `crouch`, `leftGrip`, `rightGrip`, `jawOpen` | Unabhängige Werte zwischen 0 und 1 |
| `gesture` | `None`, `Wave` oder `ThumbsUp`. Die rechte Hand blendet in die Geste ein |
| `lookAt`, `lookYaw`, `lookPitch` | Ziel in der Welt oder manuelle Blickwinkel in Grad. Positiver Pitch blickt nach unten |
| `leftHandTarget`, `rightHandTarget`, `handIK` | Weltposition und Rotation des Handgelenks. Gewicht 0 bis 1. Unerreichbare Ziele werden auf die Armlänge begrenzt |
| `groundIK`, `groundMask` | Optionale Raycasts für kleine Höhenunterschiede. Verwende nur Bodenlayer und schließe die Spielfigur aus |
| `FindJoint("RightHand")` | Transform für ein Werkzeug oder eine Waffe. Ein lokales Kind legt den Griffversatz fest |
| `ResetPose()` | T-Pose wiederherstellen. Automatische Auswertung vorher deaktivieren |

## Aufbau und Prüfumfang

Das Mesh umfasst 21.857 Vertices und 43.272 Dreiecke mit maximal vier Einflüssen pro Vertex. Die sechs Materialien sind einfarbig. Die UVs sind lokal für einzelne Flächen angelegt und überlappen sich. Für individuell bemalte Texturen empfiehlt sich ein eigener UV-Atlas.

Die 75 gewichteten Gelenke verteilen sich auf 55 Humanoid-Knochen und je Seite vier Verdrehungshilfen, vier Mittelhandknochen, ein Lid und eine Zehenspitze. Die Schulterkette verläuft von UpperChest über Shoulder zu UpperArm. Bewegungen der Schlüsselbeine und eine gleitende Gewichtung über den Ärmel verteilen die Verformung. Gesicht und Hände sind als neutrale Testgeometrie ausgelegt. Das Modell hat keine Gesichtsmimik über Blendshapes.

Die GLB-Datei und die Unity-Clips enthalten **Idle, Walk, Run, Jump, Wave, ThumbsUp und Crouch**. Walk und Run laufen auf der Stelle. Wave, ThumbsUp und Crouch sind als wiederholbare Posen vorgesehen. Die Laufzeitsteuerung erzeugt die Übergänge. In der separaten Offline-Vorschau wechseln die Tasten 1 bis 8 die Pose. Leertaste pausiert. Mit der Maus lässt sich die Figur drehen und zoomen.

Getestet mit Unity **6000.3.21f1**, Built-in Render Pipeline. Die automatisierten Tests prüfen unter anderem Mesh-Gewichte, Avatar, alle sieben Clip-Bindungen, Hand-IK, Bewegung, Sprung und die Übertragung auf eine zweite AXIS-Humanoid-Instanz. Die Vorschau rendert die GLB-Datei in WebGL. Die zehn Demos wurden zusätzlich in macOS-Spielerbuilds mit URP und HDRP 17.3.0 geprüft. Fremde Zielmodelle wurden nicht getestet.

Die Referenz zeigt bei etwa 14 bis 17 Sekunden ein Mesh und die Angabe „75 Joints“. Die Gelenkpositionen, Hierarchie, Gewichte, Bewegungen und der Quellcode wurden eigenständig entwickelt. Es wurden weder Charakterdaten noch Texturen, Audio oder Bewegungsdateien aus dem Video übernommen.
