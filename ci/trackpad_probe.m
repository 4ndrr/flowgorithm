/* Included only by the synthetic-input test executable, after the Cocoa
   gesture state machine. Run the same phase handler and editor dispatch used
   in production and inspect the real chart surface between stages. */
static uint64_t probe_chart(void) {
    uint32_t *pixels; int Wd, Ht;
    if (!w64_surface(flow_pinch.editor, &pixels, &Wd, &Ht) || flow_pinch.x < 0 || flow_pinch.y < 0) return 0;
    uint64_t hash = 1469598103934665603ull;
    for (int y = flow_pinch.y + 2; y < flow_pinch.y + flow_pinch.height - 2 && y < Ht; y += 3)
        for (int x = flow_pinch.x + 2; x < flow_pinch.x + flow_pinch.width - 2 && x < Wd; x += 7) {
            hash ^= pixels[(size_t)y * Wd + x]; hash *= 1099511628211ull;
        }
    return hash;
}

static void probe_assert(BOOL condition, const char *description) {
    if (!condition) { fprintf(stderr, "FAIL: %s\n", description); fflush(stderr); exit(1); }
    fprintf(stderr, "PASS: %s\n", description);
}

static void flow_trackpad_probe(void) {
    static int stage; static double next; static int initial_index, zoomed_index;
    static uint64_t initial, scrolled, zoomed;
    if (!g_focus || !flow_is_editor(g_focus) || !flow_pinch.count || !W(flow_pinch.editor)) return;
    double now = CFAbsoluteTimeGetCurrent();
    if (!next) next = now + 5;
    if (now < next) return;
    next = now + 2;
    w64win *editor = W(flow_pinch.editor);
    int x = flow_pinch.x + flow_pinch.width / 2, y = flow_pinch.y + flow_pinch.height / 3;
    switch(stage++) {
    case 0:
        initial = probe_chart();
        initial_index = flow_pinch.index;
        probe_assert(initial != 0 && flow_pinch.width > 100 && flow_pinch.height > 100, "registered real editor viewport");
        post(editor,0x80e1,(uint16_t)80 | ((uint64_t)(uint16_t)-140 << 16),0);
        break;
    case 1:
        scrolled = probe_chart();
        probe_assert(scrolled != 0 && scrolled != initial, "two-axis scrolling changed chart pixels");
        probe_assert(flow_pinch_event(editor,NSEventPhaseBegan,0,x,y) && flow_pinch.clip != nil &&
            flow_pinch.active, "pinch began with clipped snapshot");
        probe_assert(flow_pinch_event(editor,NSEventPhaseChanged,0.10,x,y) &&
            fabs(flow_pinch.image.transform.m11 - flow_pinch.factor) < 0.0001 &&
            flow_pinch.factor > 1, "continuous magnification changed GPU layer scale");
        probe_assert(flow_pinch.index == initial_index && probe_chart() == scrolled,
            "gesture preview retained the original chart layout");
        break;
    case 2:
        flow_pinch_event(editor,NSEventPhaseChanged,0.25,x,y);
        probe_assert(flow_pinch.factor > 1.10, "further magnification is continuous");
        flow_pinch_event(editor,NSEventPhaseEnded,0,x,y);
        probe_assert(flow_pinch.pending, "gesture queued one committed zoom");
        next = now + 8;
        break;
    case 3:
        zoomed = probe_chart(); zoomed_index = flow_pinch.index;
        probe_assert(zoomed_index > initial_index && !flow_pinch.pending && flow_pinch.clip == nil &&
            zoomed != scrolled, "sharp zoom committed and preview released");
        probe_assert(flow_pinch_event(editor,NSEventPhaseBegan,0,x,y) && flow_pinch.active,
            "second gesture began");
        flow_pinch_event(editor,NSEventPhaseChanged,-0.2,x,y);
        probe_assert(flow_pinch.factor < 1, "continuous zoom out changed layer scale");
        flow_pinch_event(editor,NSEventPhaseCancelled,0,x,y);
        probe_assert(!flow_pinch.active && !flow_pinch.pending && flow_pinch.clip == nil &&
            zoomed_index == flow_pinch.index, "cancel removed preview without changing zoom");
        post(editor,0x80e3,(uint32_t)-1,0);
        next = now + 6;
        break;
    case 4:
        probe_assert(flow_pinch.index == zoomed_index - 1, "zoom-out shortcut changed zoom index");
        post(editor,0x80e3,1,0);
        next = now + 6;
        break;
    case 5:
        probe_assert(flow_pinch.index == zoomed_index, "zoom-in shortcut restored zoom index");
        fprintf(stderr,"PASS: trackpad integration\n"); fflush(stderr);
        exit(0);
    }
}
