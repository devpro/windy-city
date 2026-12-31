# Contributing

## Build and test

```bash
dotnet build
dotnet test
```

## Options of the game

The game accepts these options, after `--`.

Option                | Effect
----------------------|--------------------------------------------------------------
`--seed 1`            | Replays the same random numbers
`--screenshot <file>` | Ignores the keyboard, saves a PNG file, then exits
`--frames 120`        | Sets the number of updates before the screenshot
`--size 3840x2160`    | Sets the size of the window, which may be larger than the screen
`--press Left,F`      | Presses keys one after the other, before the screenshot
`--hold Up,Space`     | Keeps keys down until the screenshot

## Code

File                                             | Role
-------------------------------------------------|----------------------------------------------------------------------------------------------------------------
`Track.cs`                                       | Lists the races, with the bends of each lap
`Circuit.cs`                                     | Holds the lap, its walls, and the fast line
`Car.cs`, `CarSpec.cs`                           | Move the car from the forces of its tyres
`Garage.cs`                                      | Reads the model of each car once
`CarDynamics.cs`, `Tyre.cs`                      | Follow each axle and its grip, for Sport and Real
`Weather.cs`, `Precipitation.cs`                 | Choose the light and the grip, and let rain and snow fall
`VideoSettings.cs`, `SaveFile.cs`                | Choose how much the picture costs, and keep the choices on the disk
`TyreTraces.cs`                                  | Remembers the marks and the smoke of the tyres
`Contact.cs`, `Driver.cs`                        | Keep the cars out of the walls and of each other, and drive the rivals
`Race.cs`, `LapClock.cs`                         | Run the race with its rivals, and measure the laps
`Records.cs`                                     | Keeps the best times on the disk
`Obstacles.cs`, `StreetFinder.cs`                | Stop the car in the open city, and find its street
`StreetGraph.cs`, `TrafficLights.cs`             | Join the streets into a network with lanes, and switch the lights
`Traffic.cs`, `Vehicle.cs`                       | Keep cars around the player, and drive each of them
`Crowd.cs`, `Pavements.cs`                       | Let people walk, watch the race and jump aside
`Boats.cs`, `CityLife.cs`                        | Sail the boats, and step all the life together
`Pavement.cs`                                    | Knows the roads, and the kerbs beside them
`Rumble.cs`                                      | Makes the pad shake with the tyres, the brakes, the kerbs and the hits
`Tour.cs`, `TourFile.cs`                         | Hold the sights of the free drive, and remember those that were found
`RoutePlanner.cs`                                | Finds the way to a target, and its next turn
`MapCursor.cs`, `MapPainter.cs`                  | Move over the large map, and paint it
`EngineMix.cs`, `CarSounds.cs`                   | Mix the recordings of the engine, and play the sounds of the car
`CitySounds.cs`, `SoundField.cs`                 | Play the traffic, the horns, the train and the applause, from where they are
`SoundMaker.cs`                                  | Makes the horns, the wind and the rain
`CityMap.cs`, `Polygon.cs`                       | Read the map, and work on its outlines
`CityBuilder.cs`, `Facades.cs`                   | Raise the city, and choose the look of each building
`SharedWalls.cs`                                 | Leaves out the walls that two parts of a building have in common
`NavyPier.cs`, `StreetFurniture.cs`              | Build the pier with its wheel, and the small things on the pavements and roofs
`FamousTowers.cs`                                | Builds the famous towers whose shape the map does not know
`Fountain.cs`                                    | Builds the Buckingham Fountain, and moves its water
`LandmarkModels.cs`                              | Puts the models of real places, such as the library and the federal plaza
`Landmarks.cs`                                   | Builds the statues and the signs of the famous places
`BuildingKit.cs`, `PropBuilder.cs`               | Put models on the houses of the map, and park cars
`Scenery.cs`, `SceneryView.cs`                   | Hold and draw the trees, the lamps and the objects of the streets, near with a model and far with a simple form
`SmallBuildings.cs`                              | Builds what is no house: kiosks, shelters, statues, stations and air vents
`Signs.cs`                                       | Writes the names of the streets and of the shops
`EmptyLots.cs`                                   | Finds the empty places of the map, which become parking lots
`MeshBuilder.cs`, `Images.cs`                    | Join the shapes into blocks, and load the images
`CityRenderer.cs`, `CarView.cs`, `CarPose.cs`    | Draw the city, the shadows and the cars
`LifeView.cs`, `VehicleView.cs`, `PeopleView.cs` | Draw the traffic, the people, the birds and the steam
`Coachwork.cs`                                   | Builds the bus, the van and the boat
`Menu.cs`                                        | Holds the lines of a menu
`WindyCityGame.cs`                               | Reads the keys and connects the rest
`WindyCityGame.Map.cs`                           | Shows the large map, and leads to the target

`Assets/Shaders/City.fx` gives the light.
After a change, the compiler of the same version as MonoGame makes it again, on Windows:

```bash
dotnet tool install dotnet-mgfxc --version 3.8.4.1 --tool-path <folder>
<folder>/mgfxc src/WindyCity/Assets/Shaders/City.fx src/WindyCity/Assets/Shaders/City.mgfxo /Profile:OpenGL
```

`node scripts/build_city.mjs` downloads the map again.

## Large files

Git keeps each version of a model or a sound for ever.
Only the final copy of a file is committed, never the original.
GitHub refuses a file over 100 MB.

## Run the pipeline locally

[IstarCI](https://github.com/devpro/istarci) runs the GitHub Actions pipeline in containers before the push.
`istarci add` and `istarci install-hook` set it up for this repository.
