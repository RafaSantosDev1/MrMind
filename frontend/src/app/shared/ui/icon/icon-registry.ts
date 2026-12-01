export type IconName =
  | 'alert-triangle'
  | 'arrow-left'
  | 'arrow-right'
  | 'briefcase'
  | 'check-circle-2'
  | 'chevron-down'
  | 'cookie'
  | 'external-link'
  | 'file-text'
  | 'globe'
  | 'heart'
  | 'menu'
  | 'message-circle'
  | 'monitor'
  | 'plus'
  | 'rotate-ccw'
  | 'search'
  | 'search-x'
  | 'share-2'
  | 'shield-check'
  | 'sliders-horizontal'
  | 'sparkles'
  | 'trending-up'
  | 'user'
  | 'video'
  | 'x';

export interface SvgCircle {
  readonly cx: number;
  readonly cy: number;
  readonly r: number;
}

export interface SvgRect {
  readonly x: number;
  readonly y: number;
  readonly width: number;
  readonly height: number;
  readonly rx?: number;
}

export interface SvgLine {
  readonly x1: number;
  readonly y1: number;
  readonly x2: number;
  readonly y2: number;
}

export interface IconGeometry {
  readonly paths?: readonly string[];
  readonly circles?: readonly SvgCircle[];
  readonly rects?: readonly SvgRect[];
  readonly lines?: readonly SvgLine[];
}

// Official Lucide v1.85.0 SVG geometries (synced with public/assets/icons/*.svg)
export const ICON_REGISTRY: Record<IconName, IconGeometry> = {
  'alert-triangle': {
    paths: [
      'm21.73 18-8-14a2 2 0 0 0-3.48 0l-8 14A2 2 0 0 0 4 21h16a2 2 0 0 0 1.73-3',
      'M12 9v4',
      'M12 17h.01',
    ],
  },
  'arrow-left': {
    paths: ['m12 19-7-7 7-7', 'M19 12H5'],
  },
  'arrow-right': {
    paths: ['M5 12h14', 'm12 5 7 7-7 7'],
  },
  briefcase: {
    paths: ['M16 20V4a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16'],
    rects: [{ width: 20, height: 14, x: 2, y: 6, rx: 2 }],
  },
  'check-circle-2': {
    circles: [{ cx: 12, cy: 12, r: 10 }],
    paths: ['m16 9-5.5 5.5L8 12'],
  },
  'chevron-down': {
    paths: ['m6 9 6 6 6-6'],
  },
  cookie: {
    paths: [
      'M11 17h.01',
      'M11.496 2c.324-.016.558.292.529.615a4 4 0 004.235 4.368.713.713 0 01.758.757 4 4 0 004.366 4.237c.323-.03.63.204.614.527a10 10 0 01-2.915 6.566A1 1 0 114.93 4.918 10 10 0 0111.496 2',
      'M12 12h.01',
      'M16 16h.01',
      'M16 3h.01',
      'M21 4h.01',
      'M21 8h.01',
      'M7 14h.01',
      'M9 8h.01',
    ],
  },
  'external-link': {
    paths: [
      'M15 3h6v6',
      'M10 14 21 3',
      'M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6',
    ],
  },
  'file-text': {
    paths: [
      'M6 22a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h8a2.4 2.4 0 0 1 1.704.706l3.588 3.588A2.4 2.4 0 0 1 20 8v12a2 2 0 0 1-2 2z',
      'M14 2v5a1 1 0 0 0 1 1h5',
      'M10 9H8',
      'M16 13H8',
      'M16 17H8',
    ],
  },
  globe: {
    circles: [{ cx: 12, cy: 12, r: 10 }],
    paths: ['M12 2a14.5 14.5 0 0 0 0 20 14.5 14.5 0 0 0 0-20', 'M2 12h20'],
  },
  heart: {
    paths: [
      'M2 9.5a5.5 5.5 0 0 1 9.591-3.676.56.56 0 0 0 .818 0A5.49 5.49 0 0 1 22 9.5c0 2.29-1.5 4-3 5.5l-5.492 5.313a2 2 0 0 1-3 .019L5 15c-1.5-1.5-3-3.2-3-5.5',
    ],
  },
  menu: {
    paths: ['M4 5h16', 'M4 12h16', 'M4 19h16'],
  },
  'message-circle': {
    paths: [
      'M2.992 16.342a2 2 0 0 1 .094 1.167l-1.065 3.29a1 1 0 0 0 1.236 1.168l3.413-.998a2 2 0 0 1 1.099.092 10 10 0 1 0-4.777-4.719',
    ],
  },
  monitor: {
    rects: [{ width: 20, height: 14, x: 2, y: 3, rx: 2 }],
    lines: [
      { x1: 8, x2: 16, y1: 21, y2: 21 },
      { x1: 12, x2: 12, y1: 17, y2: 21 },
    ],
  },
  plus: {
    paths: ['M5 12h14', 'M12 5v14'],
  },
  'rotate-ccw': {
    paths: ['M3 12a9 9 0 1 0 9-9 9.75 9.75 0 0 0-6.74 2.74L3 8', 'M3 3v5h5'],
  },
  search: {
    paths: ['m21 21-4.34-4.34'],
    circles: [{ cx: 11, cy: 11, r: 8 }],
  },
  'search-x': {
    paths: ['m13.5 8.5-5 5', 'm8.5 8.5 5 5', 'm21 21-4.3-4.3'],
    circles: [{ cx: 11, cy: 11, r: 8 }],
  },
  'share-2': {
    circles: [
      { cx: 18, cy: 5, r: 3 },
      { cx: 6, cy: 12, r: 3 },
      { cx: 18, cy: 19, r: 3 },
    ],
    lines: [
      { x1: 8.59, x2: 15.42, y1: 13.51, y2: 17.49 },
      { x1: 15.41, x2: 8.59, y1: 6.51, y2: 10.49 },
    ],
  },
  'shield-check': {
    paths: [
      'M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1.17 1.17 0 0 1 1.52 0C14.51 3.81 17 5 19 5a1 1 0 0 1 1 1z',
      'm9 12 2 2 4-4',
    ],
  },
  'sliders-horizontal': {
    paths: [
      'M10 5H3',
      'M12 19H3',
      'M14 3v4',
      'M16 17v4',
      'M21 12h-9',
      'M21 19h-5',
      'M21 5h-7',
      'M8 10v4',
      'M8 12H3',
    ],
  },
  sparkles: {
    paths: [
      'M11.017 2.814a1 1 0 0 1 1.966 0l1.051 5.558a2 2 0 0 0 1.594 1.594l5.558 1.051a1 1 0 0 1 0 1.966l-5.558 1.051a2 2 0 0 0-1.594 1.594l-1.051 5.558a1 1 0 0 1-1.966 0l-1.051-5.558a2 2 0 0 0-1.594-1.594l-5.558-1.051a1 1 0 0 1 0-1.966l5.558-1.051a2 2 0 0 0 1.594-1.594z',
      'M20 2v4',
      'M22 4h-4',
    ],
    circles: [{ cx: 4, cy: 20, r: 2 }],
  },
  'trending-up': {
    paths: ['M16 7h6v6', 'm22 7-8.5 8.5-5-5L2 17'],
  },
  user: {
    paths: ['M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2'],
    circles: [{ cx: 12, cy: 7, r: 4 }],
  },
  video: {
    paths: ['m16 13 5.223 3.482a.5.5 0 0 0 .777-.416V7.87a.5.5 0 0 0-.752-.432L16 10.5'],
    rects: [{ x: 2, y: 6, width: 14, height: 12, rx: 2 }],
  },
  x: {
    paths: ['M18 6 6 18', 'm6 6 12 12'],
  },
};
