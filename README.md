# Windy City

![The race on Michigan Avenue](screenshot.png)

Windy City is a racing game on the real streets of the center of Chicago, which are also open for a free drive.

> [!NOTE]
> The game is made with [MonoGame](https://monogame.net) and C#, and runs on Windows and Linux.

## Run the game

The [.NET 10 SDK](https://dotnet.microsoft.com/download) is the only requirement.

```bash
dotnet run --project src/WindyCity
```

## Circuits

Circuit           | Lap    | Way
------------------|--------|-----------------------------------------------------------------------------------------------------------------------
The Loop          | 5.5 km | Michigan Avenue, the bend of the river, two chicanes on Wacker Drive, the Willis Tower, and the lawns of Grant Park
Magnificent Mile  | 3.6 km | Two bridges over the river, the diagonal of Kingsbury Street, and uneven steps back to Michigan Avenue
Lakefront         | 3.8 km | Fast beside the lake, around the lawn of the museums, then one curve after the other through the park
Skyscraper Sprint | 2.7 km | Fast bends on Wacker Drive, a parking lot, the plaza of the Flamingo, and tight corners between the towers
Harbor Bends      | 3.6 km | The big bend of Lake Shore Drive, the road above the river, and the lawns of Millennium Park
Grant Park        | 3.9 km | A race track on the grass, with a long straight on Columbus Drive

The laps never change, so a time can always be beaten.
The menu shows the map of each circuit with the best lap and its car, and starts with Grant Park.
A checkered flag marks the start, and the dots after it go the way of the race.

## Ways to play

- **Race**: four cars, from one to five laps, and three levels for the rivals.
  The player chooses between fourteen cars, from race cars to a pickup, a tiny Lasley, two police cars and a slow taxi.
  The rivals take the fast ones.
- **Time trial**: alone against the clock.
  The best lap of each circuit, and the best race for each number of laps, are kept when the game is closed.
- **Free drive**: the walls of the race are away, and the whole center is open.
  Thirty-three sights wait there, and the panel always names the next one.
  The visit goes on another day, and the map tells again what is known about a sight that was found.
  The map also shows the start of each race: L, or X on the pad, begins the race there.
  M, or Back on the pad, opens the large map.
  A target on it gives a green way on the map and on the road, and the panel names the next turn.

## Driving

The menu offers three ways to drive, also during a pause:

- **Sport**: real tyres, with help against locked wheels, wheelspin and a full spin.
- **Real**: the same tyres without that help.
  Hard braking locks the wheels, and a locked wheel does not steer.
- **Easy**: a stable car that drifts by itself after a press in a corner.

In Sport and Real, a short pull of the hand brake in a corner starts a slide.
Power holds it in the Exterminator, which drives its rear wheels, and steering against it ends it.
The rivals always drive in Easy.

While the car rolls back, the throttle brakes it first, and then drives ahead.

## Picture

**Video**, in the menu and in the pause, sets the picture for the computer:

- **Quality**: Light suits a small computer, Balanced a common one, and Beautiful a strong graphics card.
  The game starts with Beautiful.
- **Resolution**: one of those of the screen on which the game is, or Automatic, which follows the screen.
  In full screen, the city is drawn at this resolution and the texts stay sharp.
- **Picture**: from 50% to 150% of the resolution, but a 4K picture stays at 100% at most.
- **Edges**, **Shadows** and **Details**: each part of the quality alone.
- **Reflections**: what the cars, the windows and the water mirror: only the sky, also the city, or everything, with the wet road.
- **Soft shade**: darkens the corners and the ground under the cars.
- **Frame rate** and **Screen**: show the pictures per second, and switch to full screen.

## Life in the city

Taxis, cars, vans, trucks, buses, ambulances and the police drive on the real streets, in the real directions.
They stop at red lights, keep their distance and brake for the player.
A hit pushes them away, and then they drive back into their lane.
People walk on the pavements and always jump out of the way of a car, so nobody is ever hit.
A driver who waits too long behind the player uses the horn, and the elevated train is heard from the next street.
In a race, the traffic stays behind the walls, and people watch and clap there.
The line **City** of the menu makes the streets busy, calm or empty.

## Weather

The menu and the pause change the weather and the time at any moment: sun, clouds, rain or snow, by day, in the evening or at night.
Rain leaves three quarters of the grip and snow about half, for the player and for the rivals, who brake earlier too.
In the evening the sun is low and the first lamps are on.
At night, the street lamps, the windows and the cars give the light.

## The city

The buildings stand where they do in the city, with their real outlines.
Their heights are real where the map knows them, and guessed for the small ones.
Many houses beside the streets are models, stretched a little to the shape of the real ones, but always near their real size.
The trees, the street lamps, the benches, the parking lots and the names on the shops come from the map, and others are invented only where it has none.
The Flamingo, the Picasso, the Bean, the lions of the Art Institute and the clocks of Marshall Field stand at their real places.
The blocks around the center are invented.
Navy Pier goes a kilometer into the lake, with a road around it, and its big wheel turns.

The pavement stands one kerb higher than the road: the car climbs it with a bump, and loses a little speed.

In a race and in the time trial, the blue line on the road shows the fast way, and it turns orange where the car must brake.

## Controls

Key                 | Xbox game pad        | Action
--------------------|----------------------|---------------------------------------------------------------------------------------
Enter               | Start, or A in menus | Choose, then pause and continue
Up, W or Left Shift | Right trigger        | Accelerate
Down or S           | Left trigger         | Brake, then drive back after a short stand
Left, right, A, D   | Left stick           | Steer
Space               | A                    | Hand brake: a short press in a corner starts a slide
Q, E, T             | Right stick          | Look left, right and up
R                   | Y                    | Put the car back on the road
C                   | Right shoulder       | Change the view
M                   | Back                 | Open and close the map, where Enter, A or a click sets a target, and L or X removes it
L                   | X                    | Show or hide the line, or race from a start in the free drive
F11                 | Right stick, pressed | Switch to full screen and back
Escape              | Start                | Pause and continue

The letters and the digits are read by their position: WASD is ZQSD on an AZERTY keyboard.

## Licence

The code is under the [MIT License](LICENSE).
The map, the models, the images and the sounds keep the licences of their authors, named in [CREDITS.md](CREDITS.md).

[CONTRIBUTING.md](CONTRIBUTING.md) tells how to change the game.
