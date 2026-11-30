import Foundation
import IOKit.hid

// Syntetika Touch: reads the SiS multi-touch digitizer and forwards contacts to Chrome as real
// touch events over the DevTools protocol. Chrome then sees one pointer per finger, so the
// Remote's Scenes grid can launch several clips at once. No mouse events are posted.
//
// Usage: SyntetikaTouch --port 9223 --match 127.0.0.1:7788 [--no-mode]

struct Options {
    var port = 9223
    var match = "127.0.0.1:7788"
    var setMode = true
}

let opts = Options()
var signalSources: [DispatchSourceSignal] = []
var argPort: Int? = nil
var argMatch: String? = nil
var argNoMode = false
var it = CommandLine.arguments.dropFirst().makeIterator()
while let a = it.next() {
    switch a {
    case "--port": if let v = it.next(), let n = Int(v) { argPort = n }
    case "--match": argMatch = it.next()
    case "--no-mode": argNoMode = true
    default: break
    }
}
let options = Options(port: argPort ?? opts.port, match: argMatch ?? opts.match, setMode: !argNoMode)
let forceRestoreMouse = CommandLine.arguments.contains("--restore-mouse")
if let i = CommandLine.arguments.firstIndex(of: "--logfile"), i + 1 < CommandLine.arguments.count {
    freopen(CommandLine.arguments[i + 1], "a", stderr)
}

func log(_ s: String) { FileHandle.standardError.write(("touch: " + s + "\n").data(using: .utf8)!) }

// ---- contacts -------------------------------------------------------------------------

final class TouchState {
    struct Contact {
        var x: Double
        var y: Double
        var real: Bool     // an X/Y report arrived
        var active: Bool   // TipSwitch is down
        var liftAt: Double // when TipSwitch went up (0 = never)
    }
    var contacts: [Int: Contact] = [:]   // slot (parent collection cookie) -> contact
    var maxX: Double = 5300
    var maxY: Double = 3000

    private func now() -> Double { Date().timeIntervalSinceReferenceDate }

    func value(usagePage: Int, usage: Int, slot: Int, value: Int, logicalMax: Int) {
        let key = slot > 0 ? slot : max(1, usage & 0xff)
        var c = contacts[key] ?? Contact(x: 0.5, y: 0.5, real: false, active: false, liftAt: 0)
        // The SiS descriptor puts X/Y on the Generic Desktop page (1); the touch state is on
        // the Digitizer page (13). The slot is the finger collection, so it stays the same
        // for the whole touch even when the panel renumbers ContactID.
        if usage == 0x30 {
            if logicalMax > 0 { maxX = Double(logicalMax) }
            c.x = min(1, max(0, Double(value) / maxX))
            c.real = true
            contacts[key] = c
            return
        }
        if usage == 0x31 {
            if logicalMax > 0 { maxY = Double(logicalMax) }
            c.y = min(1, max(0, Double(value) / maxY))
            c.real = true
            contacts[key] = c
            return
        }
        guard usagePage == 13 else { return }
        if usage == 0x42 { // TipSwitch
            if value != 0 {
                c.active = true
                c.liftAt = 0
            } else if c.active {
                c.active = false
                c.liftAt = now()
            }
            contacts[key] = c
        }
    }

    /// Snapshot for the bridge. A lift is held for one report interval (45 ms) so a panel that
    /// sends a partial TipSwitch report between real reports does not make a finger flash up
    /// and down (which used to launch the same clip several times).
    func snapshot() -> [Int: (Double, Double)] {
        let t = now()
        var out: [Int: (Double, Double)] = [:]
        var gone: [Int] = []
        for (key, c) in contacts {
            let alive = c.active || (c.liftAt > 0 && t - c.liftAt < 0.045)
            if !alive { gone.append(key); continue }
            if c.real && !(c.x == 0 && c.y == 0) { out[key] = (c.x, c.y) }
        }
        for key in gone { contacts.removeValue(forKey: key) }
        return out
    }
}

let state = TouchState()

// ---- Chrome DevTools touch bridge -----------------------------------------------------

final class CdpClient {
    let port: Int
    let match: String
    private var task: URLSessionWebSocketTask?
    private let wsSession = URLSession(configuration: .ephemeral)
    private var viewport = CGSize(width: 1920, height: 1080)
    private var last: [Int: (Double, Double)] = [:]
    private var nextId = 10
    private var viewportId = 100
    private var pageFocused = true
    var onFocusChange: ((Bool) -> Void)?
    private var started = Date()
    private var pageSeen = false
    private var lostAt: Date?
    var onLostForGood: (() -> Void)?

    init(port: Int, match: String) { self.port = port; self.match = match }

    func start() { poll() }

    private func poll() {
        guard task == nil else { return }
        guard let url = URL(string: "http://127.0.0.1:\(port)/json") else { return }
        log("poll \(url.absoluteString)")
        URLSession.shared.dataTask(with: url) { data, _, err in
            guard let data,
                  let list = try? JSONSerialization.jsonObject(with: data) as? [[String: Any]] else {
                log("poll failed: \(err?.localizedDescription ?? "no json")")
                self.retry()
                return
            }
            let page = list.first { ($0["type"] as? String) == "page" && (($0["url"] as? String)?.contains(self.match) ?? false) }
            guard let page, let ws = page["webSocketDebuggerUrl"] as? String, let u = URL(string: ws) else {
                log("no page for \(self.match) in \(list.count) targets")
                self.retry()
                return
            }
            DispatchQueue.main.async {
                self.pageSeen = true
                self.connect(u, targetId: page["id"] as? String ?? "")
            }
        }.resume()
    }

    private func retry() {
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.7) {
            if !self.pageSeen && Date().timeIntervalSince(self.started) > 25 {
                log("no Chrome page at \(self.match) on port \(self.port); giving up")
                self.onLostForGood?()
                return
            }
            self.poll()
        }
    }

    private func connect(_ url: URL, targetId: String) {
        guard task == nil else { return }
        let t = wsSession.webSocketTask(with: url)
        task = t
        t.resume()
        log("connected to \(url.absoluteString)")
        lostAt = nil
        // An --app window can open smaller than the screen (Chrome restores its last bounds).
        // Fullscreen it through the protocol so the page's viewport covers the panel.
        send("Page.bringToFront", [:], id: 9000)
        send("Browser.getWindowForTarget", ["targetId": targetId], id: 9001)
        queryViewport()
        receive()
        // The first fullscreen request can race the new window; ask once more after it settles.
        DispatchQueue.main.asyncAfter(deadline: .now() + 1.5) {
            self.send("Page.bringToFront", [:], id: 9000)
            self.send("Browser.getWindowForTarget", ["targetId": targetId], id: 9001)
        }
    }

    private func receive() {
        task?.receive { result in
            switch result {
            case .success(let msg):
                switch msg {
                case .string(let s): self.handle(s)
                case .data(let d): if let s = String(data: d, encoding: .utf8) { self.handle(s) }
                @unknown default: break
                }
                self.receive()
            case .failure(let err):
                log("receive failed: \(err)")
                self.dropped()
            }
        }
    }

    private func dropped() {
        task = nil
        last = [:]
        if lostAt == nil { lostAt = Date() }
        log("Chrome page went away; waiting for it")
        DispatchQueue.main.asyncAfter(deadline: .now() + 10) {
            if self.task == nil && self.lostAt != nil {
                log("Chrome page stayed away; restoring touch mode")
                self.onLostForGood?()
            }
        }
        retry()
    }

    func queryFocus() {
        send("Runtime.evaluate", ["expression": "document.hasFocus()", "returnByValue": true], id: 9100)
    }

    func endTouches() {
        guard !last.isEmpty else { return }
        let pts = last.map { point($0.key, $0.value) }
        if !pts.isEmpty { send("Input.dispatchTouchEvent", ["type": "touchEnd", "touchPoints": pts]) }
        last = [:]
    }

    func queryViewport() {
        send("Runtime.evaluate", ["expression": "JSON.stringify({w:innerWidth,h:innerHeight})", "returnByValue": true], id: viewportId)
        viewportId += 1
    }

    private func handle(_ s: String) {
        guard let d = s.data(using: .utf8),
              let o = try? JSONSerialization.jsonObject(with: d) as? [String: Any] else { return }
        if (o["id"] as? Int) == 9001,
           let r = o["result"] as? [String: Any],
           let wid = r["windowId"] as? Int {
            send("Browser.setWindowBounds", ["windowId": wid, "bounds": ["windowState": "fullscreen"]], id: 9002)
            return
        }
        if let r = o["result"] as? [String: Any],
           let rr = r["result"] as? [String: Any],
           let f = rr["value"] as? Bool {
            if f != pageFocused {
                pageFocused = f
                if !f { endTouches() }
                onFocusChange?(f)
            }
        }
        guard let r = o["result"] as? [String: Any],
              let rr = r["result"] as? [String: Any],
              let v = rr["value"] as? String,
              let vd = v.data(using: .utf8),
              let vs = try? JSONSerialization.jsonObject(with: vd) as? [String: Any],
              let w = vs["w"] as? Double, let h = vs["h"] as? Double,
              w > 1, h > 1 else { return }
        if viewport.width != w || viewport.height != h {
            viewport = CGSize(width: w, height: h)
            log("viewport \(Int(w))x\(Int(h))")
        }
    }

    private func send(_ method: String, _ params: [String: Any], id: Int? = nil) {
        let useId = id ?? nextId
        if id == nil { nextId += 1 }
        let o: [String: Any] = ["id": useId, "method": method, "params": params]
        guard let d = try? JSONSerialization.data(withJSONObject: o),
              let text = String(data: d, encoding: .utf8) else { return }
        task?.send(.string(text)) { err in if let err { log("send: \(err)") } }
    }

    private func point(_ id: Int, _ p: (Double, Double)) -> [String: Any] {
        ["x": Int(p.0 * Double(viewport.width)), "y": Int(p.1 * Double(viewport.height)),
         "id": id, "radiusX": 4, "radiusY": 4, "force": 1]
    }

    func tick(_ contacts: [Int: (Double, Double)]) {
        guard task != nil, pageFocused else { return }
        let added = contacts.keys.filter { last[$0] == nil }
        let removed = last.keys.filter { contacts[$0] == nil }
        // Ignore jitter smaller than 4 px: a tap must stay a tap, not become a scroll
        // gesture that cancels the page's press handlers and re-arms them.
        var moved = false
        for (id, p) in contacts {
            if let q = last[id],
               abs((q.0 - p.0) * Double(viewport.width)) > 4 || abs((q.1 - p.1) * Double(viewport.height)) > 4 {
                moved = true; break
            }
        }
        if added.isEmpty && removed.isEmpty && !moved { return }

        if !removed.isEmpty {
            let pts = removed.compactMap { id -> [String: Any]? in
                guard let p = last[id] else { return nil }
                return point(id, p)
            }
            if !pts.isEmpty { send("Input.dispatchTouchEvent", ["type": "touchEnd", "touchPoints": pts]) }
        }
        var current = contacts
        for id in removed { current.removeValue(forKey: id) }
        let startAdded = current.keys.filter { last[$0] == nil || removed.contains($0) }
        if !startAdded.isEmpty {
            let pts = current.map { point($0.key, $0.value) }
            if !pts.isEmpty { send("Input.dispatchTouchEvent", ["type": "touchStart", "touchPoints": pts]) }
        } else if moved || !removed.isEmpty {
            let pts = current.map { point($0.key, $0.value) }
            if !pts.isEmpty { send("Input.dispatchTouchEvent", ["type": "touchMove", "touchPoints": pts]) }
        }
        last = contacts
    }
}

// ---- HID ------------------------------------------------------------------------------

var manager: IOHIDManager?
var deviceModeElement: IOHIDElement?
var deviceForMode: IOHIDDevice?
var previousMode: Int = 1
var modeChanged = false
var currentPanelMode = 2

func setPanelMode(_ mode: Int) {
    guard currentPanelMode != mode, let d = deviceForMode else { return }
    var prev: Int32 = 1
    let r = tuc_set_device_mode(d, Int32(mode), &prev)
    log("panel mode -> \(mode) (\(r))")
    if r == 0 { currentPanelMode = mode }
}

func setMode(_ mode: Int) {
    guard let d = deviceForMode else { return }
    var prev: Int32 = 1
    let r = tuc_set_device_mode(d, Int32(mode), &prev)
    log("device mode -> \(mode) (result \(r))")
}

func restore() {
    if modeChanged { setMode(previousMode) }
    if let m = manager { IOHIDManagerClose(m, IOOptionBits(kIOHIDOptionsTypeNone)) }
}

func finish(_ why: String) {
    log("exit: \(why)")
    restore()
    exit(0)
}

let cdp = CdpClient(port: options.port, match: options.match)
cdp.onLostForGood = { finish("Chrome page lost") }

let valueCallback: IOHIDValueCallback = { context, _, _, value in
    guard let context else { return }
    let st = Unmanaged<TouchState>.fromOpaque(context).takeUnretainedValue()
    let el = IOHIDValueGetElement(value)
    let page = Int(IOHIDElementGetUsagePage(el))
    let usage = Int(IOHIDElementGetUsage(el))
    let isXY = (usage == 0x30 || usage == 0x31) && (page == 1 || page == 13)
    guard page == 13 || isXY else { return }
    var slot = 0
    if let parent = IOHIDElementGetParent(el) { slot = Int(IOHIDElementGetCookie(parent)) }
    let max = Int(IOHIDElementGetLogicalMax(el))
    st.value(usagePage: page, usage: usage, slot: slot, value: Int(IOHIDValueGetIntegerValue(value)), logicalMax: max)
}

let m = IOHIDManagerCreate(kCFAllocatorDefault, IOOptionBits(kIOHIDOptionsTypeNone))
manager = m
let matching: [String: Any] = [kIOHIDDeviceUsagePageKey: 13, kIOHIDDeviceUsageKey: 4]
IOHIDManagerSetDeviceMatching(m, matching as CFDictionary)
IOHIDManagerRegisterInputValueCallback(m, valueCallback, Unmanaged.passUnretained(state).toOpaque())
IOHIDManagerScheduleWithRunLoop(m, CFRunLoopGetMain(), CFRunLoopMode.defaultMode.rawValue)
let access = IOHIDCheckAccess(kIOHIDRequestTypeListenEvent)
if access != kIOHIDAccessTypeGranted {
    log("asking for Input Monitoring")
    _ = IOHIDRequestAccess(kIOHIDRequestTypeListenEvent)
}
let open = IOHIDManagerOpen(m, IOOptionBits(kIOHIDOptionsTypeNone))
log("listen access \(IOHIDCheckAccess(kIOHIDRequestTypeListenEvent).rawValue), manager open \(open)")

if let devices = IOHIDManagerCopyDevices(m) as? Set<IOHIDDevice> {
    for d in devices {
        let name = IOHIDDeviceGetProperty(d, kIOHIDProductKey as CFString) as? String ?? "touchscreen"
        log("device: \(name)")
        if options.setMode {
            deviceForMode = d
            var prev: Int32 = 1
            let r = tuc_set_device_mode(d, 2, &prev)
            previousMode = forceRestoreMouse ? 1 : Int(prev)
            modeChanged = r == 0 || forceRestoreMouse
            log("device mode was \(prev); set 2 -> \(r)")
        }
    }
}

cdp.onFocusChange = { focused in setPanelMode(focused ? 2 : 1) }

// The page can enter full screen (the start overlay) after the first query: follow its viewport.
Timer.scheduledTimer(withTimeInterval: 1.0, repeats: true) { _ in cdp.queryViewport() }
// Focus decides whether touches belong to the page or the desktop: a hidden page must not
// trigger clips. Unfocused: panel is a mouse; focused: panel is multi-touch.
Timer.scheduledTimer(withTimeInterval: 0.25, repeats: true) { _ in cdp.queryFocus() }

// HID state -> CDP at 60 Hz
var lastContactSig = ""
Timer.scheduledTimer(withTimeInterval: 1.0 / 60.0, repeats: true) { _ in
    let snap = state.snapshot()
    let sig = snap.keys.sorted().map(String.init).joined(separator: ",")
    if sig != lastContactSig {
        lastContactSig = sig
        if ProcessInfo.processInfo.environment["SYNTETIKA_TOUCH_DEBUG"] == "1" { log("contacts [\(sig)]") }
    }
    cdp.tick(snap)
}

for (sig, _) in [(SIGINT, 0), (SIGTERM, 0)] {
    signal(sig, SIG_IGN)
    let src = DispatchSource.makeSignalSource(signal: sig, queue: .main)
    src.setEventHandler { finish("signal \(sig)") }
    src.resume()
    signalSources.append(src)
}

cdp.start()
log("waiting for Chrome on port \(options.port)")
RunLoop.main.run()
