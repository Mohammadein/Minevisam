# The microphone character, everywhere the same

`design/mascot.js` is the full definition: shape, colours, eight acts as functions of time, and `draw(pose)` which gives SVG. Use it as it is, or port it; the apps have the same numbers (Android: `Act.kt`, `Line.mic`). This page says how it behaves.

## Shape
- viewBox `-22 -22 44 44`: its dark disc is the circle of radius 22 around the origin, `#0E1512`, in light and dark. On a dark page (`#0E1512`) the disc takes the colour of the talk button there, `#1A2520`. The other colours never change: body white, arms, stand and hands red `#E0393E`, eyes green `#1FA35B`.
- Always on its disc: the body is white and would vanish on a white page. Everything it does stays inside the disc, hands and hop included, so its room is just the disc: 44 : 44. On the website 64 to 72 px on phones, up to 100 to 130 on computers.
- Body: rounded rectangle 13.2 x 18.6 at (-6.6, -14), radius 6.6. Eyes: circles of radius 1.6 at (-2.7, -5.8) and (2.7, -5.8). A shut eye is still a line (0.28 of the height). Glad eyes are two arcs.
- Arms are the two ends of the cradle itself: from (±9.6, -2) to the hand, down at (±9.6, -3), up at (±13.2, -10.5). The hand (radius 2.3) grows when the arm goes up.
- Lean and stretch turn around the foot, (0, 12.6).

## Acts
| | ms | |
|---|---|---|
| look | 2200 | to one side, the other, blinks |
| wave | 2000 | one hand, three times; looks at the hand, then at you |
| waveBoth | 2000 | both hands, glad eyes |
| yawn | 2800 | arms and body stretch, eyes shut, mouth open |
| hop | 1500 | two small hops with a squash before and after |
| dance | 2600 | sways, one hand and then the other, glad eyes |
| wink | 1500 | leans over and winks |
| doze | 3200 | nods off, wakes with a start, looks around |

Easing is inside the functions (smoothstep ramps); play `t` evenly from 0 to 1. Every act begins and ends standing still. 30 frames a second is enough; skip a frame when the pose has not changed.

## When
- All eight come once in random order before one comes again, never the same twice in a row.
- Floating button: first after 30 s without a touch, then every 20 to 45 s (random); after 20 acts without a touch, about ten minutes, four times as seldom. A touch begins anew.
- First page: it comes when the headline is written (fades and grows from 0.7 in 400 ms), waves 600 ms later, then does something every 10 to 20 s while the page is really visible. A tap or click: the next act at once.
- Never while listening or writing. Between acts no timer but the one for the next act, nothing drawn.
- Off when the user turned it off («انیمیشن‌های میکروفون» / "Microphone animations"), and with reduced motion or battery saver: then it just stands still.
- First page, place: at the top on the left (at the right in the English page), beside the headline, never over it; the headline leaves room. It goes away with the headline when something is said.
- For screen readers it does not exist (decorative).

## Changes of shape (floating button of the apps)
- **To the line of the voice**, on a tap: the capsule shrinks and its parts become the red, white and green of the line, which then moves with the voice. Recording begins with the tap, not after it. `Line.melt` (Android), `Line.Melt` (Windows).
- **To a wheel**, while the menu around the button is open: a white wheel with eight teeth, the same eyes in its middle; the cradle goes away. `Line.wheel`, `Line.Wheel`.
