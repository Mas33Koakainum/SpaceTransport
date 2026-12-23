# Wire Connection Minigame

An Among Us-inspired wire-connecting task for SpaceTransport.

## Use
- Minigame UI is created automatically after the first scene loads.
- Select the desired task on each `Interactable` in the Inspector using **Minigame Type**: wire connection, Simon sequence, code lock, frequency matching, gear mechanism, leak sealing, or one of the four continuous ship systems. This lets you make separate prefabs for each task.
- Wire task: drag each colored connector to the matching socket.
- Light sequence: watch the randomized sequence, then repeat it with the colored buttons. A mistake generates another sequence.
- Keypad: enter the randomly generated four-digit code. Wrong attempts can be retried.
- Frequency: match the randomized frequency and amplitude sliders.
- Gears: rotate all three gears into their displayed target positions.
- Leak sealing: patch the three leaking pipe sections before time runs out.
- Finishing a task removes its interactable network object. Press **F3** to close an open minigame. Continuous system maintenance panels remain available after repair and keep simulating while closed.
- All task interfaces are generated at runtime; no UI prefab references are required.

## Configuration
All minigame UI bootstraps at runtime. To make a prefab for a task, set its `Interactable` component's **Minigame Type** before creating the prefab. This lets you make separate prefabs for each task.

Task selection and progress are local to the interacting client. Completing an ordinary task despawns its networked interactable through the existing `Interactable` RPC.

## Ciągłe systemy konserwacji

| Typ w Inspectorze | Mechanika | Odczyt | Sterowanie |
|---|---|---|---|
| `PressureMaintenance` | Utrzymuj ciśnienie mimo ubytku w kabinie. | kPa | Zawór dopływu i zawór odpowietrzania |
| `ThermalMaintenance` | Odprowadzaj ciepło z urządzeń. | °C | Przełącznik i moc pompy chłodzącej oraz żaluzje radiatora; moc 0 i zamknięte żaluzje pozwalają zimnemu układowi się ogrzać |
| `PowerMaintenance` | Dopasuj moc każdej magistrali do wyświetlanego zapotrzebowania. | % przeciążenia | Trzy suwaki magistral A/B/C; panel pokazuje wartość docelową i obecną |
| `OxygenMaintenance` | Uzupełniaj tlen zużywany przez załogę; większy dopływ zawsze podnosi poziom O₂. | % O₂ | Zawór regeneracji z widocznym odczytem ustawienia |

Każda symulacja działa w czasie rzeczywistym również po zamknięciu panelu. Obiekt i lampka panelu pokazują stan: niebieski — stabilny, żółty — zagrożenie, czerwony — krytyczny. Dłuższy stan krytyczny uruchamia awarię kaskadową. Naprawa polega na ręcznej regulacji i utrzymaniu parametru w bezpiecznym zakresie przez 6 sekund; postęp spada, gdy parametr ponownie wyjdzie z zakresu. Na panelu zielony pasek pokazuje cel, a biały znacznik bieżący odczyt. Cel O₂ poszerzono do 19–23%.

## Konfiguracja w Unity krok po kroku

1. Otwórz projekt w Unity `6000.0.67f1` i poczekaj na zakończenie kompilacji skryptów. Jeśli pojawi się pytanie o TMP Essentials, wybierz **Import TMP Essentials**.
2. Otwórz scenę `Assets/Scenes/SampleScene.unity` (lub scenę statku, na której chcesz dodać stanowiska).
3. W Hierarchy wybierz obiekt/prefab, który ma być stanowiskiem. Najprościej użyć osobnego obiektu dla każdego systemu, np. `Panel_Cisnienie`, `Panel_Termika`, `Panel_Zasilanie`, `Panel_Tlen`.
4. Upewnij się, że obiekt ma widoczny model albo prosty mesh, Collider (np. Box Collider) oraz `NetworkObject`. Dodaj `Interactable`, jeśli go nie ma.
5. W komponencie `Interactable` ustaw `Minigame Type` na odpowiedni typ: `Pressure Maintenance`, `Thermal Maintenance`, `Power Maintenance` albo `Oxygen Maintenance`.
6. Ustaw Collider tak, żeby obejmował panel i można było w niego wycelować z odległości do 3 metrów. Interakcja jest na klawiszu `F`; panel zamyka `F3`.
7. Jeśli stanowisko jest prefabem sieciowym, dodaj go do listy **Network Prefabs** w używanym `NetworkManager` i umieść instancję w scenie albo zespawnuj ją z serwera, tak jak pozostałe interaktywne obiekty.
8. Powtórz kroki 3–7 dla pozostałych trzech systemów, wybierając inny `Minigame Type` na każdym obiekcie.
9. Naciśnij **Play**, podejdź do panelu, wyceluj i naciśnij `F`. Obserwuj wskaźnik oraz zmieniaj sterowanie, zanim stan przejdzie na czerwony. Zamknij panel klawiszem `F3` i sprawdź, że stan nadal się zmienia.
10. Żeby dostroić trudność, otwórz `Assets/Scripts/ContinuousShipSystemMinigame.cs`. W metodzie `Simulate` zmień szybkości ubytku, skoku i awarii; progi żółty/czerwony oraz wymagane 6 sekund są zdefiniowane obok obliczania `dangerLimit`, `criticalLimit` i `repairTime`.

Interfejsy są generowane w runtime, więc nie trzeba ręcznie tworzyć Canvasów ani przypisywać referencji TMP.
