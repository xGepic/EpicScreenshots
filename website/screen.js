// EpicScreenshots website: the invented desktop and the Capture cut from it, drawn with canvas 2D.
// All coordinates are the screen's own pixels (1920 × 1080); the Capture's are relative to the Region's corner.
export const SCREEN = [1920, 1080], WIN = [120, 64, 1180, 900], PAGE = [120, 148, 1180, 816], CHAT = [1360, 220, 470, 640], REGION = [170, 206, 1040, 600];
const FONT = '"Mona Sans", "Segoe UI", system-ui, sans-serif', RED = '#e53935';
const clamp = v => Math.min(1, Math.max(0, v));

export function canvas(w, h, s = 1) {
  const c = document.createElement('canvas'); c.width = w * s; c.height = h * s;
  const x = c.getContext('2d'); x.scale(s, s);
  return [c, x];
}

const pen = x => ({
  rect(a, b, w, h, fill, r = 0) { x.fillStyle = fill; x.beginPath(); x.roundRect(a, b, w, h, r); x.fill(); },
  text(s, a, b, size = 18, fill = '#1f2733', weight = 400, align = 'left') {
    x.font = `${weight} ${size}px ${FONT}`; x.fillStyle = fill; x.textAlign = align; x.fillText(s, a, b);
    return x.measureText(s).width;
  }
});

export function drawWall(x) {
  const { rect, text } = pen(x), g = x.createLinearGradient(0, 0, 1920, 1080);
  g.addColorStop(0, '#2d5083'); g.addColorStop(1, '#101d33'); x.fillStyle = g; x.fillRect(0, 0, 1920, 1080);
  x.fillStyle = 'rgba(120,170,255,.10)';
  x.beginPath(); x.ellipse(1500, 1150, 900, 520, -.35, 0, 7); x.fill();
  x.beginPath(); x.ellipse(1750, 980, 620, 300, -.5, 0, 7); x.fill();
  rect(0, 1032, 1920, 48, '#0b1220');
  ['#4a88e6', '#2f4468', '#2f4468', '#e0a33a', '#2f4468', '#3f9d6d', '#2f4468'].forEach((c, i) => rect(813 + i * 44, 1042, 28, 28, c, 7));
  text('10:24', 1896, 1062, 15, '#dfe7f5', 400, 'right');
}

// The order's lines, in the Capture's coordinates. The Annotations point at them.
const DUE = [560, 178], TAG_Y = 36, BTN = [36, 506, 214, 46];

export function drawBrowser(x, de) {
  const say = (d, e) => de ? d : e, { rect, text } = pen(x), [wx, wy, ww, wh] = WIN, [ox, oy] = REGION;
  const num = s => de ? s : s.replace(',', '.');
  x.save(); x.beginPath(); x.roundRect(wx, wy, ww, wh, 10); x.clip();
  rect(wx, wy, ww, wh, '#ffffff');
  rect(wx, wy, ww, 44, '#d9e0ea');
  rect(wx + 14, wy + 8, 236, 36, '#f4f6f9', [8, 8, 0, 0]); text(say('Bestellung 1042', 'Order 1042'), wx + 32, wy + 32, 14);
  rect(wx, wy + 44, ww, 40, '#f4f6f9');
  rect(wx + 104, wy + 50, ww - 240, 28, '#e6ebf2', 14); text('shop.example/orders/1042', wx + 122, wy + 69, 14, '#5d6777');
  for (let i = 0; i < 3; i++) rect(wx + 24 + i * 26, wy + 58, 12, 12, '#b6c0ce', 6);
  rect(wx, wy + 84, ww, 58, '#eef1f5');
  text('Kontor', wx + 50, wy + 120, 19, '#131a24', 700);
  [say('Bestellungen', 'Orders'), say('Kunden', 'Customers'), say('Lager', 'Stock')].forEach((s, i) => text(s, wx + 170 + i * 130, wy + 120, 15, i ? '#5d6777' : '#131a24', i ? 400 : 600));

  x.translate(ox, oy);
  const tw = text(say('Bestellung 1042', 'Order 1042'), 36, 62, 34, '#131a24', 600);
  rect(52 + tw, TAG_Y, 132, 30, '#fdeccd', 15);
  // a tooltip that was open when the key was pressed: frozen, it is still there
  rect(52 + tw, TAG_Y + 38, de ? 232 : 168, 30, '#243042', 6); text(say('Erinnerung noch nicht gesendet', 'No reminder sent yet'), 64 + tw, TAG_Y + 58, 13, '#ffffff');
  text(say('Nicht bezahlt', 'Not paid'), 118 + tw, TAG_Y + 20, 14, '#8a5a00', 600, 'center');
  text(say('Kunde', 'Customer'), 36, 118, 14, '#66707f', 600);
  ['Erika Mustermann', 'erika@mail.example', say('Musterweg 7, 1010 Wien', '7 Sample Lane, 1010 Vienna')].forEach((s, i) => text(s, 36, 148 + i * 30, 18));
  text(say('Zahlung', 'Payment'), DUE[0], 118, 14, '#66707f', 600);
  ['IBAN AT00 0000 0000 0000 0000', say('Fällig seit 3 Tagen', '3 days overdue'), say('Rechnung, 14 Tage netto', 'Invoice, 14 days net')].forEach((s, i) => text(s, DUE[0], 148 + i * 30, 18));
  rect(36, 240, 968, 1, '#d8dee8');
  [say('Artikel', 'Item'), say('Menge', 'Qty'), '€'].forEach((s, i) => text(s, [36, 760, 1004][i], 272, 14, '#66707f', 600, i ? 'right' : 'left'));
  [[say('Schreibtischlampe', 'Desk lamp'), '1', '89,00'], [say('Notizbuch A5', 'Notebook A5'), '3', '23,70'], [say('Gutschein', 'Voucher'), '1', '−11,80']].forEach((row, r) => {
    row.forEach((s, i) => text(num(s), [36, 760, 1004][i], 314 + r * 44, 18, '#1f2733', 400, i ? 'right' : 'left'));
    rect(36, 332 + r * 44, 968, 1, '#eaeef4');
  });
  text(say('Summe', 'Total'), 760, 466, 20, '#131a24', 600, 'right'); text(num('100,90'), 1004, 466, 20, '#131a24', 600, 'right');
  rect(...BTN, '#243042', 8);   // not the page's action blue: that belongs to the one button a visitor can press
  text(say('Erinnerung senden', 'Send reminder'), BTN[0] + BTN[2] / 2, 535, 16, '#ffffff', 600, 'center');
  rect(310, 506, 150, 46, '#eef2f8', 8); text(say('Stornieren', 'Cancel order'), 385, 535, 16, '#1f2733', 400, 'center');
  x.restore();
}

// `dots` is the typing indicator's lit dot, or -1 for none.
export function drawChat(x, de, dots = -1) {
  const say = (d, e) => de ? d : e, { rect, text } = pen(x), [cx, cy, cw, ch] = CHAT;
  rect(cx, cy, cw, ch, '#1b2230', 10);
  rect(cx + 22, cy + 18, 36, 36, '#3f6fc2', 18); text('L', cx + 40, cy + 42, 16, '#ffffff', 600, 'center');
  text('Lena', cx + 72, cy + 34, 17, '#eef3fb', 600); text(say('Buchhaltung', 'Accounting'), cx + 72, cy + 54, 13, '#8593a8');
  rect(cx, cy + 72, cw, 1, '#323c4c');
  const bubble = (y, w, lines, mine) => {
    const bx = mine ? cx + cw - 22 - w : cx + 22;
    rect(bx, y, w, 22 + lines.length * 24, mine ? '#2b5fb8' : '#2b3444', 12);
    lines.forEach((s, i) => text(s, bx + 16, y + 30 + i * 24, 16, '#eef3fb'));
  };
  bubble(cy + 96, 300, say(['Bei welcher Bestellung', 'fehlt die Zahlung?'], ['Which order is missing', 'its payment?']), false);
  bubble(cy + 186, 262, say(['Bei 1042. Moment,', 'ich zeig’s dir.'], ['Order 1042. One moment,', 'I’ll show you.']), true);
  if (dots >= 0) {
    rect(cx + 22, cy + 276, 78, 40, '#2b3444', 12);
    for (let i = 0; i < 3; i++) rect(cx + 40 + i * 16, cy + 291, 9, 9, i === dots ? '#eef3fb' : '#66728a', 5);
  }
  rect(cx + 22, cy + ch - 62, cw - 44, 40, '#2b3444', 10); text(say('Nachricht schreiben', 'Write a message'), cx + 40, cy + ch - 36, 15, '#8593a8');
}

// The whole screen on one canvas: what a visitor without the 3D scene sees. Frozen, with the Region bright.
export function drawFlat(x, de, live) {
  const [rx, ry, rw, rh] = REGION;
  drawWall(x); drawBrowser(x, de); drawChat(x, de);
  if (live) return;   // the screen before the key is pressed
  x.fillStyle = 'rgba(0,0,0,.55)'; x.beginPath(); x.rect(0, 0, 1920, 1080); x.rect(rx, ry, rw, rh); x.fill('evenodd');
  x.strokeStyle = '#388BFD'; x.lineWidth = 2; x.strokeRect(rx, ry, rw, rh);
}

// The Capture and its six kinds of Annotation. `a` holds how far each is drawn, 0 to 1:
// {box, arrow, text, number, spotlight, blur}. `base` is the picture itself, `over` the marks that lie on top of it.
export function makeCapture(de, s) {
  const [rx, ry, rw, rh] = REGION, [crop, cx] = canvas(rw, rh, s), [blurred, bx] = canvas(rw, rh, s), [small, sx] = canvas(rw / 16, rh / 16);
  cx.translate(-rx, -ry); drawBrowser(cx, de);
  // The Blur Box: shrunk to a sixteenth and enlarged again, twice, so no letter survives.
  sx.drawImage(crop, 0, 0, rw / 16, rh / 16); sx.drawImage(small, 0, 0, rw / 16, rh / 16, 0, 0, rw / 20, rh / 20); sx.drawImage(small, 0, 0, rw / 20, rh / 20, 0, 0, rw / 16, rh / 16);
  bx.imageSmoothingQuality = 'high'; bx.drawImage(small, 0, 0, rw, rh);

  cx.font = `400 18px ${FONT}`;
  const due = cx.measureText(de ? 'Fällig seit 3 Tagen' : '3 days overdue').width;
  cx.font = `600 34px ${FONT}`;
  const tag = 52 + cx.measureText(de ? 'Bestellung 1042' : 'Order 1042').width + 132;
  const note = de ? 'Das hier meine ich' : 'This is the one', box = [DUE[0] - 12, DUE[1] - 24, due + 24, 36];
  const tail = [box[0] + box[2] + 92, 96], tip = [box[0] + box[2] + 8, box[1] - 4];
  const badges = [[tag + 30, TAG_Y + 15], [BTN[0] + BTN[2] + 30, BTN[1] + BTN[3] / 2]];
  const spot = [20, 18, 1000, 212],   // the order's head and both blocks, with the note on them, stay bright
  blurs = [[28, 158, 290, 58], [DUE[0] - 8, 128, 318, 26]];
  const grow = ([a, b, w, h], k) => [a, b, w * k, h * k];   // a box grows from its corner, like the drag that draws it

  return {
    base(x, a) {
      x.drawImage(crop, 0, 0, rw, rh);
      blurs.forEach((b, i) => {
        const [u, v, w, h] = grow(b, clamp(a.blur * 2 - i));
        if (w > 1) x.drawImage(blurred, u * s, v * s, w * s, h * s, u, v, w, h);
      });
      if (a.spotlight > 0) {
        x.fillStyle = `rgba(0,0,0,${.55 * clamp(a.spotlight * 3)})`;
        x.beginPath(); x.rect(0, 0, rw, rh); x.rect(...grow(spot, a.spotlight)); x.fill('evenodd');
      }
    },
    over(x, a) {
      x.clearRect(0, 0, rw, rh);
      x.strokeStyle = x.fillStyle = RED; x.lineWidth = 4; x.lineCap = x.lineJoin = 'round';
      if (a.box > 0) x.strokeRect(...grow(box, a.box));
      if (a.arrow > 0) {
        const d = [tip[0] - tail[0], tip[1] - tail[1]], n = Math.hypot(...d), p = [tail[0] + d[0] * a.arrow, tail[1] + d[1] * a.arrow], ang = Math.atan2(d[1], d[0]);
        x.beginPath(); x.moveTo(...tail); x.lineTo(...p);
        for (const t of [-.5, .5]) { x.moveTo(...p); x.lineTo(p[0] - Math.cos(ang + t) * Math.min(20, n * a.arrow), p[1] - Math.sin(ang + t) * Math.min(20, n * a.arrow)); }
        x.stroke();
      }
      if (a.text > 0) { x.font = `500 24px ${FONT}`; x.textAlign = 'left'; x.fillText(note.slice(0, Math.ceil(note.length * a.text)), tail[0] - 40, tail[1] - 16); }
      badges.forEach(([u, v], i) => {
        const k = clamp(a.number * 2 - i);
        if (!k) return;
        x.fillStyle = RED; x.beginPath(); x.arc(u, v, 18 * k, 0, 7); x.fill();
        x.fillStyle = '#fff'; x.font = `700 ${22 * k}px ${FONT}`; x.textAlign = 'center'; x.fillText(i + 1, u, v + 8 * k);
      });
    }
  };
}
