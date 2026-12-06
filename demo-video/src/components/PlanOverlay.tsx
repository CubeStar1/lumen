import { interpolate } from "remotion";
import plan from "../data/indian.json";
import { clamp, easeOut, sans } from "../theme";

/** Where the plan's outer wall centrelines sit in the input photo (1600 × 1280 px), measured from its wall lines. */
const PX_PER_M = 112.2;
const ORIGIN = { x: 177.5 + 5.228 * PX_PER_M, y: 128.5 + 4.461 * PX_PER_M };
export const PHOTO = { width: 1600, height: 1280 };

const toPx = ([x, y]: readonly number[]) => [ORIGIN.x + x * PX_PER_M, ORIGIN.y - y * PX_PER_M] as const;

const FILL: Record<string, string> = {
  bedroom: "#C9D8F2",
  kitchen: "#F2C6BC",
  bathroom: "#C3E3DE",
  hallway: "#EAE4D6",
  staircase: "#DCD5EA",
  garage: "#DDE0E5",
  other: "#ECE8DF",
};
export const INK = "#101B2D";
export const DOOR = "#1F9D5B";

const titleCase = (name: string) =>
  name
    .toLowerCase()
    .replace(/\(.*\)/, "")
    .trim()
    .replace(/\b\w/g, (c) => c.toUpperCase());

type Props = { readonly time: number; readonly scanStart: number; readonly scanEnd: number };

/** The extracted plan drawn in photo pixel space, so it lands exactly on the walls it was read from. */
export const PlanOverlay = ({ time, scanStart, scanEnd }: Props) => {
  const scanAt = (py: number) => scanStart + ((scanEnd - scanStart) * py) / PHOTO.height;
  return (
    <svg viewBox={`0 0 ${PHOTO.width} ${PHOTO.height}`} style={{ position: "absolute", inset: 0, width: "100%", height: "100%" }}>
      {plan.rooms.map((room, i) => (
        <polygon
          key={room.name + i}
          points={room.poly.map((p) => toPx(p).join(",")).join(" ")}
          fill={FILL[room.type] ?? FILL.other}
          opacity={interpolate(time, [scanEnd + 4 + i * 3, scanEnd + 22 + i * 3], [0, 0.92], clamp)}
        />
      ))}
      {plan.walls.map((wall, i) => {
        const [ax, ay] = toPx(wall.a);
        const [bx, by] = toPx(wall.b);
        const start = scanAt(Math.min(ay, by));
        const p = interpolate(time, [start, start + 14], [0, 1], { ...clamp, easing: easeOut });
        return (
          <line
            key={i}
            x1={ax}
            y1={ay}
            x2={ax + (bx - ax) * p}
            y2={ay + (by - ay) * p}
            stroke={INK}
            strokeWidth={wall.ext ? 22 : 12}
            strokeLinecap="square"
            opacity={p > 0 ? 1 : 0}
          />
        );
      })}
      {plan.walls.flatMap((wall, i) => {
        const [ax, ay] = toPx(wall.a);
        const [bx, by] = toPx(wall.b);
        const length = Math.hypot(bx - ax, by - ay) || 1;
        const ux = (bx - ax) / length;
        const uy = (by - ay) / length;
        return wall.open.map((o, j) => {
          const s = (o.o - o.w / 2) * PX_PER_M;
          const e = (o.o + o.w / 2) * PX_PER_M;
          const p = interpolate(time, [scanEnd + 14 + j * 2, scanEnd + 28 + j * 2], [0, 1], { ...clamp, easing: easeOut });
          return (
            <g key={`${i}-${j}`} opacity={p}>
              <line x1={ax + ux * s} y1={ay + uy * s} x2={ax + ux * e} y2={ay + uy * e} stroke="#FFFFFF" strokeWidth={wall.ext ? 28 : 18} />
              <line x1={ax + ux * s} y1={ay + uy * s} x2={ax + ux * (s + (e - s) * p)} y2={ay + uy * (s + (e - s) * p)} stroke={DOOR} strokeWidth={10} />
            </g>
          );
        });
      })}
      {plan.rooms
        .filter((room) => room.area >= 4)
        .map((room, i) => {
          const [cx, cy] = toPx(room.c);
          const t = time - scanEnd - 30 - i * 3;
          return (
            <g
              key={room.name}
              transform={`translate(${cx} ${cy + interpolate(t, [0, 16], [14, 0], { ...clamp, easing: easeOut })})`}
              opacity={interpolate(t, [0, 12], [0, 1], clamp)}
              fontFamily={sans}
              textAnchor="middle"
            >
              <text y={-4} fontSize={38} fontWeight={600} fill={INK}>
                {titleCase(room.name)}
              </text>
              <text y={34} fontSize={28} fill="#5D584F">
                {room.area.toFixed(1)} m²
              </text>
            </g>
          );
        })}
    </svg>
  );
};
