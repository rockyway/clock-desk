// The live headline and widget. Times come from the visitor's own clock and browser time zone data.
(() => {
  const mine = Intl.DateTimeFormat().resolvedOptions().timeZone || "Etc/UTC";
  // The visitor's own city comes first, marked as in the app, followed by four others.
  const others = [
    ["San Francisco", "America/Los_Angeles", "pink"],
    ["New York", "America/New_York", "orange"],
    ["London", "Europe/London", "blue"],
    ["Tokyo", "Asia/Tokyo", "teal"],
    ["Sydney", "Australia/Sydney", "red"],
  ];
  const known = others.find(([, zone]) => zone === mine);
  const shown = [
    [known ? known[0] : mine.split("/").pop().replaceAll("_", " "), mine, "green"],
    ...others.filter(c => c !== known).slice(0, 4),
  ];
  const city = document.getElementById("city");
  const answer = document.getElementById("answer");
  const sky = document.getElementById("sky");
  const widget = document.getElementById("widget");

  const formats = new Map();
  function read(zone, now) {
    if (!formats.has(zone)) {
      formats.set(zone, new Intl.DateTimeFormat("en-GB", {
        timeZone: zone, hourCycle: "h23", weekday: "short", day: "numeric", month: "short", year: "numeric",
        hour: "2-digit", minute: "2-digit", second: "2-digit",
      }));
    }
    const p = Object.fromEntries(formats.get(zone).formatToParts(now).map(x => [x.type, x.value]));
    const asUtc = Date.parse(`${p.day} ${p.month} ${p.year} ${p.hour}:${p.minute}:${p.second} UTC`);
    const offset = Math.round((asUtc - now) / 60000);
    return { ...p, hourNumber: +p.hour, dayNumber: Math.floor(asUtc / 864e5), offset };
  }

  const isNight = t => t.hourNumber < 6 || t.hourNumber >= 18;

  function utc(offset) {
    const m = Math.abs(offset);
    const two = n => String(n).padStart(2, "0");
    return `UTC${offset < 0 ? "−" : "+"}${two(Math.floor(m / 60))}:${two(m % 60)}`;
  }

  function verdict(t) {
    const weekend = t.weekday === "Sat" || t.weekday === "Sun";
    const h = t.hourNumber;
    if (h < 6) return "Yes. Let them sleep.";
    if (h < 8) return "A bit early. Let them have coffee first.";
    if (h < 18) return weekend ? "No, but it’s the weekend there." : "No, go ahead.";
    if (h < 21) return "Not yet, but the workday is over there.";
    return "Yes, probably. Try tomorrow.";
  }

  const cells = shown.map(([name, zone, color]) => {
    const cell = document.createElement("div");
    cell.className = `cell ${color}${zone === mine ? " main" : ""}`;
    const [label, time, offset, date] = ["b", "strong", "span", "span"].map(tag => cell.appendChild(document.createElement(tag)));
    label.append(name, document.createElement("i"));
    date.className = "date";
    widget.append(cell);
    return { zone, cell, time, offset, date };
  });

  function tick() {
    const now = Math.floor(Date.now() / 1000) * 1000;
    const local = read(mine, now);
    for (const c of cells) {
      const t = read(c.zone, now);
      const days = t.dayNumber - local.dayNumber;
      c.time.textContent = `${t.hour}:${t.minute}:${t.second}`;
      c.offset.textContent = utc(t.offset);
      c.date.textContent = `${days ? (days > 0 ? "Tomorrow" : "Yesterday") : t.weekday}, ${t.day} ${t.month}`;
      c.date.classList.toggle("other", days !== 0);
      c.cell.classList.toggle("night", isNight(t));
    }
    const t = read(city.value, now);
    const text = `${verdict(t)} It’s ${t.hour}:${t.minute} there.`;
    if (answer.textContent !== text) answer.textContent = text;
    sky.classList.toggle("night", isNight(t));
    setTimeout(tick, 1000 - (Date.now() % 1000) + 5);
  }

  // Size the list to the chosen name, so the question mark sits right after it.
  function fit() {
    const ruler = document.createElement("span");
    ruler.textContent = city.selectedOptions[0].textContent;
    ruler.className = "ruler";
    city.parentNode.append(ruler);
    city.style.width = `calc(${Math.ceil(ruler.getBoundingClientRect().width)}px + 0.75em)`;
    ruler.remove();
  }

  city.addEventListener("change", () => {
    fit();
    const t = read(city.value, Date.now());
    answer.textContent = `${verdict(t)} It’s ${t.hour}:${t.minute} there.`;
    sky.classList.toggle("night", isNight(t));
  });
  addEventListener("resize", fit);
  document.fonts?.ready.then(fit);
  fit();
  tick();
})();
