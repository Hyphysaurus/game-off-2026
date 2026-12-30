# Shiftbox | Life-size play and the kid-shaped minis

**Handoff for Claude · 26 December 2026 · Design experiments to test**

> Could someone play Shiftbox for 30 minutes entirely at life size, without shrinking, and still have an excellent platforming adventure?

The player wants to explore that question before adding Micro or Macro. Keep Toy and life size as the two playable sizes for now. The experiments below are proposals. The character choice, new abilities and changes to shift charges are open.

## Why focus here

In `Assets/_Game/Resources/SizeLocks.asset`, 47 minigames are exclusive to Toy and 24 to life size. Shared games and free exploration fall outside those counts. Look at what players actually do. Toy gets to race, climb and improvise routes. Many life-size activities involve standing at a table or throw line. Give the larger body reasons to run, jump, aim and change the room, with rewards it can reach on its own.

Use the design lessons the player likes in Odyssey, Wonder, Bananza and Zelda. Reward an unexpected route, let a familiar object surprise the player, make weight satisfying, and let simple physical rules combine. A good test is whether someone sees a second way to solve a problem and immediately wants to try it.

## First session | Try the house as it stands

Start at life size on a save with the relevant areas open. Try the playroom, garden, treehouse and street for 30 minutes. Leave shifting available. Record when and why you first want to shrink. Distinguish a tempting toy route from a blocked doorway, awkward camera, unreachable reward or lack of something interesting to do. Note any spontaneous detour or voluntary replay. If the fun runs out early, record the time.

## First prototype | The unstoppable marble

Build one short course on the garage floor with existing props. A rolling ball needs to ring a bell. Keep the player on foot and in control throughout.

1. **Shape the route.** Lift and rotate a book to make a ramp. Place a ruler as a guide or bank the ball off a box. Let both solutions work.
2. **Race the ball.** Release it, take a shortcut over the boxes and deliberately ground-pound one end of a rocker to pop the ball across a gap. A gentler slope should buy more time. A faster run should reward a well-timed jump.
3. **Reward the larger body.** Let the player earn and collect the star entirely at life size. Reset a missed ball immediately while keeping the layout. Afterwards, the course can double as an optional Toy ride.

Compare the existing drop-triggered stomp with an intentional airborne input. Check camera clearance, readable landings and whether players can aim and set down heavy objects without fighting the controls. Start solo. The existing stomp is disabled in parties.

## Character test | Does the larger form read as a kid?

The player pointed out **character minis with genuinely childlike proportions** and is interested in bringing them in. Identify the exact models and check availability first. D-0415 adopted “life size” because the current bodies read as adults. Keep that wording and existing body options while comparing silhouettes.

Show the current body and one kid-shaped mini at the same gameplay height beside a door, chair and toy car. Compare running, lifting a box, landing and shifting. Check hands, foot placement, camera and clothing. Then ask whether the mini should be a selectable look or the default. Keep the same collision and reach for this first comparison so the art test stays separate from movement tuning.

## Follow-ups if the first test is fun

- **Pillow fort.** Arrange chairs, pillows and a blanket to build a climbable fort. Try a second construction. Explore the interior as Toy afterwards.
- **Backyard waterworks.** Aim sprinklers and redirect water to float a bridge or turn a wheel. Let the changed water level open a second route.
- **Neighborhood playground.** Chain a fence vault, swing, trampoline and rooftop landing. Try a noisy shortcut that wakes the dog and a quiet route past it.
- **Shift economy.** In a separate mixed-size test, compare normal charges with free shifts inside the puzzle. The 26 December 10:57 play log recorded five empty-charge refusals. Check whether changing the rule helps experimentation.

## Three more patterns worth borrowing

- **Teach, twist, combine.** Introduce the rocker by bouncing a ball into a bell at arm’s reach. Reverse the setup so the ball launches the life-size player onto the garage shelf. Then let the player choose which one takes the high route. One rule supports three puzzles.
- **Let the shortcut be the prize.** Unroll the garden hose from a high landing. It stays as a line back to the clubhouse. Let the player spot the coiled hose from below long before reaching it.
- **Give a familiar room a second set of rules.** Start the laundry spin cycle. With every thump, unsecured objects creep across the floor. Time a jump from a sliding basket, or wedge it in place with a heavy box. Let the player stop the machine and try another solution.

## Where to start in Unity

Under `Assets/_Game/Scripts/`, see `Player/KidStomp.cs`, `Interaction/ThirdPersonGrab.cs`, `Interaction/Grabbable.cs` and `Room/LaunchPad.cs`. For the model comparison, see `Player/PlayerBody.cs`, `Data/PlayerBodySettings.cs`, `Player/PlayerFeet.cs` and `Characters/FootPlant.cs` (D-0614). The current scale settings are Toy 1 and life size 35.

Bring back the first moment the player wanted to shrink, the most replayed interaction, and a side-by-side character comparison. Use those findings to choose the next experiment. Amusement Park could extend a successful life-size course later. Adventure Land, Planets and Microorganisms can wait.
