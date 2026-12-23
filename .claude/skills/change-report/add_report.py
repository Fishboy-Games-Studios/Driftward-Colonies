#!/usr/bin/env python3
"""Adds or replaces the Report page of a ticket artifact.

    python3 add_report.py --html <artifact.html> --data <report.json>
    python3 add_report.py --data <report.json> --check        (only checks the data)

The artifact is the scratch copy made from the ticket-artifact template. The data file is described
in SKILL.md; example.json is a full one. Every problem in the data is printed in one run. Running it
again on the same file replaces the report it wrote before and leaves the ticket page alone.
"""
import argparse
import html
import json
import math
import re
import sys

ESCAPE = html.escape

# metric -> (tag colour, tag background, levels from best to worst)
METRICS = {
    'Efficiency': ('#DB941A', '#412F10', ['O(1)', 'O(log n)', 'O(n)', 'O(n log n)', 'O(n²)', 'O(2ⁿ)']),
    'Understandability': ('#F1D93B', '#413B10', ['Obvious', 'Straightforward', 'Deducible', 'Misleading', 'Puzzling']),
    'Malleability': ('#ABC71F', '#394110', ['Configurable', 'Data-driven', 'Adjustable', 'Refactorable', 'Prohibitive']),
    'Cohesion': ('#2DBE89', '#10412F', ['Strong', 'Extraneous', 'Partial', 'Weak']),
    'Coupling': ('#C6F2B0', '#124412', ['Trivial', 'Encapsulated', 'Simple', 'Complex', 'Document', 'Interactive', 'Superfluous']),
    'Fidelity': ('#22C3CE', '#103E41', ['Complete', 'Extraneous', 'Partial', 'Poor']),
    'Robustness': ('#2DA5E1', '#103141', ['Proven', 'Resilient', 'Strong', 'Tested', 'Fragile']),
    'Convenience': ('#4083E7', '#102441', ['Seamless', 'Easy', 'Straightforward', 'Convoluted', 'Prohibitive']),
    'Abstraction': ('#B0D1F2', '#102941', ['Complete', 'Opaque', 'Porous', 'Critical']),
    'Adaptability': ('#915AE2', '#241041', ['Enabling', 'Straightforward', 'Convoluted', 'Prohibitive', 'Closed']),
    'Alignment': ('#C449DA', '#3A1041', ['Complete', 'Extraneous', 'Partial', 'Poor']),
    'Redundancy': ('#E3549C', '#411029', ['Distinct', 'Minor', 'Critical', 'Redundant']),
}
# level colours by scale length, best to worst
LEVEL_COLOURS = {
    4: [('#31B96A', '#104125'), ('#6AC731', '#234110'), ('#D1B635', '#413910'), ('#D6433D', '#411210')],
    5: [('#31B96A', '#104125'), ('#4BC431', '#194110'), ('#ABCE31', '#364110'), ('#D29937', '#412F10'), ('#D6433D', '#411210')],
    6: [('#31B96A', '#104125'), ('#3AC131', '#134110'), ('#83CA31', '#2B4110'), ('#D0CD34', '#414110'), ('#D38738', '#412910'),
        ('#D6433D', '#411210')],
    7: [('#31B96A', '#104125'), ('#31C034', '#104111'), ('#6AC731', '#234110'), ('#ABCE31', '#364110'), ('#D1B635', '#413910'),
        ('#D37C39', '#412510'), ('#D6433D', '#411210')],
}
CHANGES = ('', 'add', 'mod', 'del')
LINK_KINDS = ('comp', 'agg', 'assoc', 'dep', 'inherit')

AREA_WIDTH, AREA_HEIGHT, AREA_STEP_X, AREA_STEP_Y, AREA_MARGIN_X, AREA_MARGIN_Y = 160, 56, 255, 160, 60, 30
SOCKET_BACK, SOCKET_RADIUS, BALL_RADIUS, PAIR_OFFSET = 15, 8.5, 5, 10
CLASS_MARGIN, CLASS_MIN_WIDTH, CLASS_MIN_HEIGHT, CLASS_PORT_STEP, CLASS_STACK_GAP = 20, 160, 36, 14, 30
LANE_FIRST, LANE_STEP, GAP_MIN, DIAMOND = 12, 7, 75, 16

problems = []


def problem(text):
    problems.append(text)


def words(text):
    """Escapes text and turns `name` into the page's code-name style."""
    return re.sub(r'`([^`]+)`', r'<span class="fn">\1</span>', ESCAPE(str(text), quote=False))


def shown(change, after):
    return change != ('add' if not after else 'del')


def css_class(change):
    return ' ' + change if change else ''


# ------------------------------------------------------------------ areas: component diagram

def area_rects(areas):
    rects = {}
    for name, box in areas['boxes'].items():
        rects[name] = (AREA_MARGIN_X + box['col'] * AREA_STEP_X, AREA_MARGIN_Y + box['row'] * AREA_STEP_Y, AREA_WIDTH, AREA_HEIGHT)
    return rects


def leave_rect(rect, inside, outside):
    """The point where the line from inside to outside crosses the rect's edge."""
    x, y, width, height = rect
    dx, dy = outside[0] - inside[0], outside[1] - inside[1]
    steps = []
    if dx:
        steps.append(((x + width if dx > 0 else x) - inside[0]) / dx)
    if dy:
        steps.append(((y + height if dy > 0 else y) - inside[1]) / dy)
    step = min(steps)
    return (inside[0] + dx * step, inside[1] + dy * step)


def area_points(link, rects, pairs):
    if link.get('points'):
        return [tuple(point) for point in link['points']]
    source, target = rects[link['from']], rects[link['to']]
    start = (source[0] + source[2] / 2, source[1] + source[3] / 2)
    end = (target[0] + target[2] / 2, target[1] + target[3] / 2)
    if (link['to'], link['from']) in pairs:
        length = math.hypot(end[0] - start[0], end[1] - start[1])
        shift = (-(end[1] - start[1]) / length * PAIR_OFFSET, (end[0] - start[0]) / length * PAIR_OFFSET)
        start, end = (start[0] + shift[0], start[1] + shift[1]), (end[0] + shift[0], end[1] + shift[1])
    points = [leave_rect(source, start, end), leave_rect(target, end, start)]
    for name, (x, y, width, height) in rects.items():
        if name in (link['from'], link['to']):
            continue
        for step in range(1, 20):
            px = points[0][0] + (points[1][0] - points[0][0]) * step / 20
            py = points[0][1] + (points[1][1] - points[0][1]) * step / 20
            if x - 4 <= px <= x + width + 4 and y - 4 <= py <= y + height + 4:
                problem('areas: the line %s -> %s runs through %s. Move a box, or give this link "points" that go around it.'
                        % (link['from'], link['to'], name))
                return points
    return points


def area_svg(areas, after):
    rects = area_rects(areas)
    pairs = {(link['from'], link['to']) for link in areas['links']}
    out = []
    for link in areas['links']:
        if not shown(link.get('change', ''), after):
            continue
        change = css_class(link.get('change', ''))
        points = area_points(link, rects, pairs)
        (x1, y1), (x2, y2) = points[-2], points[-1]
        length = math.hypot(x2 - x1, y2 - y1) or 1
        ux, uy = (x2 - x1) / length, (y2 - y1) / length
        cx, cy = x2 - ux * SOCKET_BACK, y2 - uy * SOCKET_BACK
        px, py = -uy, ux
        back = (cx - ux * SOCKET_RADIUS, cy - uy * SOCKET_RADIUS)
        out.append('<polyline class="ln%s" points="%s"/>' % (change, ' '.join('%.1f,%.1f' % point for point in points[:-1] + [back])))
        out.append('<path class="ln%s" d="M%.1f %.1f A%s %s 0 0 1 %.1f %.1f"/>'
                   % (change, cx + px * SOCKET_RADIUS, cy + py * SOCKET_RADIUS, SOCKET_RADIUS, SOCKET_RADIUS,
                      cx - px * SOCKET_RADIUS, cy - py * SOCKET_RADIUS))
        out.append('<circle class="open%s" cx="%.1f" cy="%.1f" r="%d"/>' % (change, cx, cy, BALL_RADIUS))
        out.append('<line class="ln%s" x1="%.1f" y1="%.1f" x2="%.1f" y2="%.1f"/>' % (change, cx + ux * BALL_RADIUS, cy + uy * BALL_RADIUS, x2, y2))
    count = 0
    for name, box in areas['boxes'].items():
        if not shown(box.get('change', ''), after):
            continue
        count += 1
        change = css_class(box.get('change', ''))
        x, y, width, height = rects[name]
        out.append('<rect class="bx%s" x="%d" y="%d" width="%d" height="%d"/>' % (change, x, y, width, height))
        out.append('<rect class="bx ic%s" x="%d" y="%d" width="15" height="11"/><rect class="bx ic%s" x="%d" y="%d" width="8" height="3"/>'
                   '<rect class="bx ic%s" x="%d" y="%d" width="8" height="3"/>'
                   % (change, x + width - 22, y + 7, change, x + width - 26, y + 9, change, x + width - 26, y + 13))
        out.append('<text class="st" x="%d" y="%d">«%s»</text><text class="nm" x="%d" y="%d">%s</text>'
                   % (x + width / 2, y + 24, ESCAPE(areas.get('stereotype', 'subsystem')), x + width / 2, y + 43, ESCAPE(name)))
    right = max(rect[0] + rect[2] for rect in rects.values()) + AREA_MARGIN_X
    bottom = max(rect[1] + rect[3] for rect in rects.values()) + AREA_MARGIN_Y
    for link in areas['links']:
        for point in link.get('points') or []:
            right, bottom = max(right, point[0] + 20), max(bottom, point[1] + 20)
    label = 'Component diagram, %s: %d areas' % ('after' if after else 'before', count)
    return '<svg viewBox="0 0 %d %d" role="img" aria-label="%s."><g>%s</g></svg>' % (right, bottom, label, ''.join(out)), right


# ------------------------------------------------------------------ classes: class relation diagram

def class_layout(classes):
    """Places every box and port once, from all boxes and links, so before and after line up."""
    boxes, links = classes['boxes'], classes['links']
    column = {name: box['col'] for name, box in boxes.items()}
    side = [link for link in links if link['kind'] != 'inherit']
    width = max(CLASS_MIN_WIDTH, max(len(name) for name in boxes) * 8.2 + 20)
    leaving, arriving = {}, {}
    for link in side:
        leaving[link['from']] = leaving.get(link['from'], 0) + 1
        arriving[link['to']] = arriving.get(link['to'], 0) + 1
    height = {name: max(CLASS_MIN_HEIGHT, CLASS_PORT_STEP * max(leaving.get(name, 0), arriving.get(name, 0)) + 10) for name in boxes}

    columns = max(column.values()) + 1
    gap_load = [0] * columns
    for link in side:
        gap_load[column[link['from']]] += 1
        if column[link['to']] - column[link['from']] > 1:
            gap_load[column[link['to']] - 1] += 1
    left, x = [], CLASS_MARGIN
    for index in range(columns):
        left.append(x)
        x += width + max(GAP_MIN, 2 * LANE_FIRST + LANE_STEP * gap_load[index] + DIAMOND)

    top, stack = {}, {}
    for name, box in boxes.items():
        if 'y' in box:
            top[name] = box['y']
        else:
            top[name] = stack.get(box['col'], CLASS_MARGIN)
        stack[box['col']] = max(stack.get(box['col'], CLASS_MARGIN), top[name] + height[name] + CLASS_STACK_GAP)
    rect = {name: (left[column[name]], top[name], width, height[name]) for name in boxes}
    for name, (x1, y1, w1, h1) in rect.items():
        for other, (x2, y2, w2, h2) in rect.items():
            if name < other and column[name] == column[other] and y1 < y2 + h2 + 8 and y2 < y1 + h1 + 8:
                problem('classes: %s and %s overlap in column %d. Change a "y" or move one to another column.' % (name, other, column[name]))
    total_width = left[-1] + width + CLASS_MARGIN
    total_height = max(y + h for _, y, _, h in rect.values()) + CLASS_MARGIN + 3 * LANE_STEP
    return {'column': column, 'rect': rect, 'left': left, 'width': width, 'size': (total_width, total_height)}


def class_svg(classes, layout, after):
    column, rect, left, width = layout['column'], layout['rect'], layout['left'], layout['width']
    links = [link for link in classes['links'] if shown(link.get('change', ''), after)]
    shown_links = {id(link) for link in links}
    # an unchanged box with no line in this diagram is only here for the other one, so it is left out
    linked = {end for link in links for end in (link['from'], link['to'])}
    names = [name for name, box in classes['boxes'].items()
             if shown(box.get('change', ''), after) and (box.get('change') or name in linked)]

    def middle(name):
        return rect[name][1] + rect[name][3] / 2

    # ports are placed from every link, shown or not, so a box's lines keep their place in both diagrams
    port, leaving, arriving = {}, {}, {}
    for index, link in enumerate(classes['links']):
        if link['kind'] == 'inherit':
            continue
        leaving.setdefault(link['from'], []).append(index)
        arriving.setdefault(link['to'], []).append(index)
    all_links = classes['links']
    for name, indexes in leaving.items():
        indexes.sort(key=lambda i: (middle(all_links[i]['to']), column[all_links[i]['to']]))
        x, y, w, h = rect[name]
        for place, index in enumerate(indexes):
            port[(index, 'from')] = (x + w, y + h * (place + 1) / (len(indexes) + 1))
    for name, indexes in arriving.items():
        indexes.sort(key=lambda i: (middle(all_links[i]['from']), -column[all_links[i]['from']]))
        x, y, w, h = rect[name]
        for place, index in enumerate(indexes):
            port[(index, 'to')] = (x, y + h * (place + 1) / (len(indexes) + 1))

    lanes, channels = {}, []

    def lane_after(gap):
        used = lanes.get(('out', gap), 0)
        lanes[('out', gap)] = used + 1
        return left[gap] + width + LANE_FIRST + used * LANE_STEP

    def lane_before(col):
        used = lanes.get(('in', col), 0)
        lanes[('in', col)] = used + 1
        return left[col] - DIAMOND - LANE_FIRST - used * LANE_STEP

    def free_row(first, last, wanted):
        rows = []
        for y in range(8, int(layout['size'][1]) - 4, LANE_STEP):
            clear = all(not (rect[name][1] - 7 <= y <= rect[name][1] + rect[name][3] + 7) for name in rect if first < column[name] < last)
            if clear and all(abs(y - used) > 5 for used in channels):
                rows.append(y)
        if not rows:
            return wanted
        best = min(rows, key=lambda row: abs(row - wanted))
        channels.append(best)
        return best

    out = []
    order = sorted(range(len(all_links)), key=lambda i: (column[all_links[i]['to']] - column[all_links[i]['from']], port.get((i, 'from'), (0, 0))[1]))
    for index in order:
        link = all_links[index]
        kind = link['kind'] if after else link.get('kindBefore', link['kind'])
        if link['kind'] == 'inherit':
            if id(link) not in shown_links:
                continue
            change = css_class(link.get('change', ''))
            cx, cy, cw, ch = rect[link['from']]
            px, py, pw, ph = rect[link['to']]
            tip_x, tip_y = px + pw / 2, (py + ph if cy > py else py)
            direction = 1 if cy > py else -1
            start_y = cy if cy > py else cy + ch
            out.append('<polyline class="ln%s" points="%.1f,%.1f %.1f,%.1f"/>' % (change, cx + cw / 2, start_y, tip_x, tip_y + direction * 12))
            out.append('<polygon class="open%s" points="%.1f,%.1f %.1f,%.1f %.1f,%.1f"/>'
                       % (change, tip_x, tip_y, tip_x - 7, tip_y + direction * 12, tip_x + 7, tip_y + direction * 12))
            continue
        (sx, sy), (dx, dy) = port[(index, 'from')], port[(index, 'to')]
        first, last = column[link['from']], column[link['to']]
        # lanes are taken even for a hidden link so the shown ones do not move between before and after
        cap = DIAMOND if kind in ('comp', 'agg') else 0
        if last == first + 1:
            if abs(sy - dy) > 0.5:
                lane = lane_after(first)
                points = [(sx, sy), (lane, sy), (lane, dy), (dx - cap, dy)]
            else:
                points = [(sx, sy), (dx - cap, dy)]
        else:
            lane_out, lane_in = lane_after(first), lane_before(last)
            row = free_row(first, last, (sy + dy) / 2)
            points = [(sx, sy), (lane_out, sy), (lane_out, row), (lane_in, row), (lane_in, dy), (dx - cap, dy)]
        if id(link) not in shown_links:
            continue
        change = css_class(link.get('change', ''))
        out.append('<polyline class="ln%s%s" points="%s"/>' % (' dash' if kind == 'dep' else '', change, ' '.join('%.1f,%.1f' % point for point in points)))
        if kind in ('comp', 'agg'):
            out.append('<polygon class="%s%s" points="%.1f,%.1f %.1f,%.1f %.1f,%.1f %.1f,%.1f"/>'
                       % ('fill' if kind == 'comp' else 'open', change, dx, dy, dx - 8, dy - 5, dx - DIAMOND, dy, dx - 8, dy + 5))
            if link.get('mult'):
                out.append('<text class="mul" x="%.1f" y="%.1f">%s</text>' % (dx - DIAMOND - 2, dy - 7, ESCAPE(link['mult'])))
        else:
            out.append('<polyline class="ln%s" points="%.1f,%.1f %.1f,%.1f %.1f,%.1f"/>' % (change, dx - 9, dy - 5, dx, dy, dx - 9, dy + 5))
    for name in names:
        x, y, w, h = rect[name]
        out.append('<rect class="bx%s" x="%.1f" y="%.1f" width="%.1f" height="%.1f"/><text class="nm" x="%.1f" y="%.1f">%s</text>'
                   % (css_class(classes['boxes'][name].get('change', '')), x, y, w, h, x + w / 2, y + h / 2 + 4.5, ESCAPE(name)))
    label = 'Class relation diagram, %s: %d classes' % ('after' if after else 'before', len(names))
    return '<svg viewBox="0 0 %d %d" role="img" aria-label="%s."><g>%s</g></svg>' % (layout['size'][0], layout['size'][1], label, ''.join(out))


# ------------------------------------------------------------------ metrics: cards and dialogs

def tag(metric, level):
    colour, background, levels = METRICS[metric]
    level_colour, level_background = LEVEL_COLOURS[len(levels)][levels.index(level)]
    return ('<span class="mtag"><span class="mh" style="--b:%s;--f:%s">%s</span><span class="lh" style="--b:%s;--f:%s">%s</span></span>'
            % (background, colour, metric, level_background, level_colour, ESCAPE(level)))


def scale(metric, level):
    levels = METRICS[metric][2]
    at = levels.index(level)
    level_colour = LEVEL_COLOURS[len(levels)][at][0]
    ticks = ''.join('<span class="tk%s"%s><i></i><b>%s</b></span>'
                    % (' on' if index == at else '', ' style="--lv:%s"' % level_colour if index == at else '', ESCAPE(name))
                    for index, name in enumerate(levels))
    return ('<div class="scale" role="img" aria-label="%s: %s, level %d of %d, best on the left" style="--n:%d">%s</div>'
            % (metric, ESCAPE(level), at + 1, len(levels), len(levels), ticks))


def actions(part_id, title):
    return ('<span class="acts"><button type="button" id="more-%s" data-send="More on %s (%s)" disabled>More</button>'
            '<button type="button" id="ask-%s" data-ask disabled>Ask</button></span>' % (part_id, part_id, ESCAPE(title), part_id))


def metrics_html(data):
    out = ['<p class="sub">%s</p><div class="mgrid">' % words(data.get('metricsIntro', 'Open a card for the scale and the reason behind each level.'))]
    dialogs = []
    for number, unit in enumerate(data['metrics'], 1):
        part_id, name = 'M%d' % number, ESCAPE(unit['unit'])
        tags = ''.join(tag(metric, level) for metric, level, _ in unit['ratings'])
        out.append('<section class="part mcard" id="%s" data-title="%s" data-dialog="dlg-%s"><div class="phead"><span class="lbl">%s</span>'
                   '<h2><button type="button" class="mopen" aria-haspopup="dialog" aria-controls="dlg-%s"><span class="fn">%s</span></button></h2></div>'
                   '<span class="dl">%s</span><div class="mcol">%s</div><div class="mfoot">%s</div></section>'
                   % (part_id, name, part_id, part_id, part_id, name, ESCAPE(unit['level']), tags, actions(part_id, unit['unit'])))
        rows = ''.join('<div class="mrow">%s<div class="mbody">%s<p class="why2">%s</p></div></div>' % (tag(metric, level), scale(metric, level), words(reason))
                       for metric, level, reason in unit['ratings'])
        dialogs.append('<dialog class="mdlg" id="dlg-%s" aria-labelledby="dlgh-%s"><div class="phead"><span class="lbl">%s</span>'
                       '<h2 id="dlgh-%s"><span class="fn">%s</span></h2><span class="acts"><button type="button" class="mclose">Close</button></span></div>'
                       '<span class="dl">%s · scale runs best on the left to worst on the right</span><div class="mrows">%s</div></dialog>'
                       % (part_id, part_id, part_id, part_id, name, ESCAPE(unit['level']), rows))
    out.append('</div>')
    if data.get('notRated'):
        out.append('<p class="sub">%s</p>' % words(data['notRated']))
    return ''.join(out) + ''.join(dialogs)


# ------------------------------------------------------------------ the page

LEGEND = ('<div class="legend"><span><i class="u"></i>unchanged</span><span><i class="m"></i>modified (before and after)</span>'
          '<span><i class="d"></i>removed (before only)</span><span><i class="a"></i>added (after only)</span></div>')
AREA_KEY = 'component diagram · ball = provides · socket = requires · lines carry no direction'
CLASS_KEY = ('class relation, textbook UML dialect (diamond on the part end) · filled diamond = composition · open diamond = aggregation · '
             'arrow = association · dashed arrow = dependency · triangle = inherits · name-only boxes')


def part(part_id, title, body):
    return ('<section class="part" id="%s" data-title="%s"><div class="phead"><span class="lbl">%s</span><h2>%s</h2>%s</div>%s</section>'
            % (part_id, title, part_id, title, actions(part_id, title), body))


def note(data, key):
    return '<p class="sub">%s</p>' % words(data[key]['note']) if data[key].get('note') else ''


def report_html(data):
    tabs, panels = [], []

    def add_tab(name, panel_id, body):
        first = not tabs
        tabs.append('<button type="button" role="tab" id="rtab-%s" aria-controls="%s" aria-selected="%s">%s</button>'
                    % (name.lower(), panel_id, 'true' if first else 'false', name))
        panels.append('    <div class="panel" id="%s" role="tabpanel" aria-labelledby="rtab-%s"%s>%s</div>\n'
                      % (panel_id, name.lower(), '' if first else ' hidden', body))

    if data.get('areas'):
        before, width = area_svg(data['areas'], False)
        after, _ = area_svg(data['areas'], True)
        frame = '<div class="arch cmpt" style="--w:%dpx">%s</div>'
        add_tab('Areas', 'report', part('R1', 'Areas',
                '<div class="pair"><div class="pane"><h3>Before</h3>%s</div><div class="pane"><h3>After</h3>%s</div></div>%s<p class="nota">%s</p>%s'
                % (frame % (width, before), frame % (width, after), LEGEND, AREA_KEY, note(data, 'areas'))))
    if data.get('classes'):
        layout = class_layout(data['classes'])
        frame = '<div class="arch crd" style="--w:%dpx">%s</div>'
        add_tab('Classes', 'report-classes' if tabs else 'report', part('R2', 'Classes',
                '<div class="stackd"><h3>Before</h3>%s</div><div class="stackd"><h3>After</h3>%s</div>%s<p class="nota">%s</p>%s'
                % (frame % (layout['size'][0] * 0.72, class_svg(data['classes'], layout, False)),
                   frame % (layout['size'][0] * 0.72, class_svg(data['classes'], layout, True)), LEGEND, CLASS_KEY, note(data, 'classes'))))
    if data.get('metrics'):
        add_tab('Metrics', 'report-metrics' if tabs else 'report', metrics_html(data))
    return ('<!-- report:page -->\n  </div>\n\n  <div class="page" id="page-report" hidden>\n'
            '    <div class="rhead"><div class="keyline"><span class="key">Change report</span><span>%s</span></div><h2>%s</h2><p class="sub">%s</p></div>\n'
            '    <div class="tabs" id="rtabs"><div role="tablist" aria-label="Report tabs">%s</div></div>\n%s  </div>\n<!-- /report:page -->\n\n'
            % (words(data['source']), words(data['title']), words(data['summary']), ''.join(tabs), ''.join(panels)))


NAV = ('<!-- report:nav -->\n  <nav class="pages" aria-label="Pages"><a href="#start" id="pg-ticket" aria-current="page">Ticket</a>'
       '<a href="#report" id="pg-report">Report</a></nav>\n\n  <div class="page" id="page-ticket">\n<!-- /report:nav -->\n')

CSS = '''/* report:css */
.pages { display: flex; gap: 6px; }
.pages a { font-size: 0.8rem; text-decoration: none; padding: 4px 14px; border-radius: 999px; border: 1px solid var(--border); background: var(--card); color: var(--muted); }
.pages a:hover { color: var(--ink); border-color: var(--border-strong); }
.pages a[aria-current="page"] { background: var(--accent); border-color: var(--accent); color: var(--on-accent); font-weight: 500; }
.page { display: grid; gap: 18px; min-width: 0; }
.page[hidden] { display: none; }
.rhead { display: grid; gap: 4px; }
.rhead h2 { font-size: 1.15rem; font-weight: 600; margin: 0; }
.arch { overflow-x: auto; }
.arch svg { display: block; margin: 0 auto; width: 100%; height: auto; }
.arch.cmpt svg { max-width: var(--w); }
.arch.crd svg { min-width: var(--w); }
.arch .bx { fill: var(--card); stroke: var(--ink); stroke-width: 1.3; }
.arch .ln { stroke: var(--ink); stroke-width: 1.3; fill: none; }
.arch .dash { stroke-dasharray: 6 4; }
.arch .fill { fill: var(--ink); stroke: var(--ink); stroke-width: 1.3; }
.arch .open { fill: var(--card); stroke: var(--ink); stroke-width: 1.3; }
:root { --c-add: #1E7F4A; --c-add-bg: rgba(30,127,74,.12); --c-mod: #2460B3; --c-mod-bg: rgba(36,96,179,.11); --c-del: #B3372F; --c-del-bg: rgba(179,55,47,.12); }
:root[data-theme="dark"] { --c-add: #4FCB86; --c-add-bg: rgba(79,203,134,.16); --c-mod: #6FA8F5; --c-mod-bg: rgba(111,168,245,.15); --c-del: #F0807A; --c-del-bg: rgba(240,128,122,.16); }
.arch .bx.add { stroke: var(--c-add); fill: var(--c-add-bg); stroke-width: 1.8; }
.arch .bx.mod { stroke: var(--c-mod); fill: var(--c-mod-bg); stroke-width: 1.8; }
.arch .bx.del { stroke: var(--c-del); fill: var(--c-del-bg); stroke-width: 1.8; }
.arch .bx.ic.add, .arch .bx.ic.mod, .arch .bx.ic.del { fill: var(--card); stroke-width: 1.3; }
.arch .ln.add { stroke: var(--c-add); stroke-width: 1.8; } .arch .ln.mod { stroke: var(--c-mod); stroke-width: 1.8; } .arch .ln.del { stroke: var(--c-del); stroke-width: 1.8; }
.arch .fill.add { fill: var(--c-add); stroke: var(--c-add); } .arch .fill.mod { fill: var(--c-mod); stroke: var(--c-mod); } .arch .fill.del { fill: var(--c-del); stroke: var(--c-del); }
.arch .open.add { stroke: var(--c-add); stroke-width: 1.8; } .arch .open.mod { stroke: var(--c-mod); stroke-width: 1.8; } .arch .open.del { stroke: var(--c-del); stroke-width: 1.8; }
.legend { display: flex; flex-wrap: wrap; gap: 6px 16px; font-size: 0.8rem; color: var(--muted); }
.legend span { display: inline-flex; align-items: center; gap: 6px; }
.legend i { width: 14px; height: 10px; border: 2px solid; border-radius: 2px; box-sizing: border-box; }
.legend .a { border-color: var(--c-add); background: var(--c-add-bg); } .legend .m { border-color: var(--c-mod); background: var(--c-mod-bg); } .legend .d { border-color: var(--c-del); background: var(--c-del-bg); } .legend .u { border-color: var(--ink); border-width: 1px; }
.arch .nm { font-family: var(--body); font-size: 13.5px; font-weight: 500; fill: var(--ink); text-anchor: middle; }
.arch .st { font-family: var(--mono); font-size: 10.5px; fill: var(--muted); text-anchor: middle; }
.arch .mul { font-family: var(--mono); font-size: 11px; fill: var(--muted); text-anchor: end; }
.pair { display: grid; grid-template-columns: 1fr 1fr; gap: 14px; }
@media (max-width: 1100px) { .pair { grid-template-columns: 1fr; } }
.pane { border: 1px solid var(--border); border-radius: 8px; padding: 10px 12px 12px; display: grid; gap: 8px; min-width: 0; align-content: start; }
.pane h3, .stackd h3 { font-family: var(--mono); font-size: 0.74rem; font-weight: 500; letter-spacing: 0.08em; text-transform: uppercase; color: var(--muted); margin: 0; }
.stackd { display: grid; gap: 8px; min-width: 0; }
.stackd + .stackd { border-top: 1px solid var(--border); padding-top: 12px; }
.nota, .dl { font-family: var(--mono); font-size: 0.76rem; color: var(--muted); }
.mgrid { display: grid; grid-template-columns: repeat(auto-fill, minmax(270px, 1fr)); gap: 14px; align-items: start; }
.mcard { cursor: pointer; gap: 10px; align-content: start; }
.mcard:hover { border-color: var(--border-strong); }
.mcard h2 { min-width: 0; }
.mopen { all: unset; cursor: pointer; overflow-wrap: anywhere; }
.mopen:focus-visible { outline: 2px solid var(--accent); outline-offset: 3px; border-radius: 4px; }
.mcol { display: grid; gap: 6px; justify-items: start; }
.mfoot { display: flex; }
.mfoot .acts { margin-left: auto; }
.mdlg { background: var(--card); color: var(--ink); border: 1px solid var(--border-strong); border-radius: 12px; padding: 18px 20px 20px; width: min(760px, 92vw); max-height: 86vh; overflow: auto; }
.mdlg[open] { display: grid; gap: 10px; }
.mdlg::backdrop { background: rgba(0,0,0,.55); }
.mrows { display: grid; }
.mrow { border-top: 1px solid var(--border); padding: 12px 0 10px; }
.mtag { display: inline-flex; white-space: nowrap; font-size: 0.82rem; letter-spacing: .06em; }
.mtag .mh { border: 1px solid; border-radius: 12px 0 0 12px; padding: 1px 10px; }
.mtag .lh { border: 1px solid; border-left: 0; border-radius: 0 12px 12px 0; padding: 1px 10px; }
/* the tag colours are tuned for dark; the light theme draws the same hue as a pale fill with dark text */
.mtag span { background: color-mix(in srgb, var(--f) 20%, #fff); color: color-mix(in srgb, var(--f) 42%, #000); border-color: color-mix(in srgb, var(--f) 62%, #000); font-weight: 400; }
:root[data-theme="dark"] .mtag span { background: var(--b); color: var(--f); border-color: var(--f); font-weight: 300; }
.mbody { display: grid; gap: 6px; padding: 10px 0 2px 2px; }
.scale { display: grid; grid-template-columns: repeat(var(--n), minmax(0, 1fr)); position: relative; max-width: 620px; }
.scale::before { content: ""; position: absolute; left: calc(50% / var(--n)); right: calc(50% / var(--n)); top: 6px; height: 2px; background: var(--border-strong); }
.scale .tk { display: grid; justify-items: center; gap: 5px; position: relative; }
.scale .tk i { width: 8px; height: 8px; margin-top: 3px; border-radius: 50%; background: var(--card); border: 2px solid var(--border-strong); box-sizing: border-box; }
.scale .tk b { font-family: var(--mono); font-size: 0.68rem; font-weight: 400; color: var(--faint); text-align: center; overflow-wrap: anywhere; }
.scale .tk.on i { width: 14px; height: 14px; margin-top: 0; background: var(--lv); border-color: var(--lv); }
:root:not([data-theme="dark"]) .scale .tk.on i { background: color-mix(in srgb, var(--lv) 72%, #000); border-color: color-mix(in srgb, var(--lv) 72%, #000); }
.scale .tk.on b { color: var(--ink); font-weight: 500; }
.why2 { font-size: 0.88rem; color: var(--ink); max-width: 70ch; margin: 0; }
/* /report:css */
'''

SCRIPT = '''<!-- report:script -->
<script>
// report page: a hash that starts with "report" shows the report page and picks its tab; anything else is the ticket page
(function () {
  var ticket = document.getElementById('page-ticket'), report = document.getElementById('page-report');
  var toTicket = document.getElementById('pg-ticket'), toReport = document.getElementById('pg-report');
  var tabs = [].slice.call(document.querySelectorAll('#rtabs [role="tab"]'));
  function showTab(id) {
    tabs.forEach(function (tab) {
      var on = tab.getAttribute('aria-controls') === id;
      tab.setAttribute('aria-selected', on ? 'true' : 'false');
      document.getElementById(tab.getAttribute('aria-controls')).hidden = !on;
    });
  }
  function route() {
    var id = location.hash.slice(1), onReport = id.indexOf('report') === 0;
    ticket.hidden = onReport; report.hidden = !onReport;
    (onReport ? toReport : toTicket).setAttribute('aria-current', 'page');
    (onReport ? toTicket : toReport).removeAttribute('aria-current');
    if (onReport) {
      var known = tabs.some(function (tab) { return tab.getAttribute('aria-controls') === id; });
      showTab(known ? id : 'report');
    }
  }
  tabs.forEach(function (tab) {
    tab.addEventListener('click', function () {
      var id = tab.getAttribute('aria-controls'); showTab(id);
      try { history.replaceState(null, '', '#' + id); } catch (e) {}
    });
  });
  window.addEventListener('hashchange', route);
  route();
  // metric cards: a click opens the card's dialog; Close, Esc and a click on the backdrop shut it
  [].forEach.call(document.querySelectorAll('.mcard'), function (card) {
    var dialog = document.getElementById(card.getAttribute('data-dialog'));
    if (!dialog || !dialog.showModal) return;
    card.addEventListener('click', function (e) { if (!e.target.closest('.acts')) dialog.showModal(); });
    dialog.addEventListener('click', function (e) { if (e.target === dialog || e.target.closest('.mclose')) dialog.close(); });
  });
})();
</script>
<!-- /report:script -->
'''


# ------------------------------------------------------------------ checking the data

def check_boxes(where, section, keys):
    boxes = section.get('boxes') or {}
    if not boxes:
        problem('%s: "boxes" is empty.' % where)
    for name, box in boxes.items():
        for key in keys:
            if not isinstance(box.get(key), int):
                problem('%s: box %s needs a whole number "%s".' % (where, name, key))
        if box.get('change', '') not in CHANGES:
            problem('%s: box %s has change "%s"; use add, mod, del or leave it out.' % (where, name, box['change']))
    for link in section.get('links') or []:
        label = '%s -> %s' % (link.get('from'), link.get('to'))
        for end in ('from', 'to'):
            if link.get(end) not in boxes:
                problem('%s: link %s names %s, which is not a box.' % (where, label, link.get(end)))
        if link.get('change', '') not in CHANGES:
            problem('%s: link %s has change "%s"; use add, mod, del or leave it out.' % (where, label, link['change']))
        for end in ('from', 'to'):
            box = boxes.get(link.get(end)) or {}
            if box.get('change') == 'add' and link.get('change') != 'add':
                problem('%s: link %s touches the added box %s, so the link must be "add" too.' % (where, label, link[end]))
            if box.get('change') == 'del' and link.get('change') != 'del':
                problem('%s: link %s touches the removed box %s, so the link must be "del" too.' % (where, label, link[end]))
    return boxes


def check(data):
    for key in ('title', 'source', 'summary'):
        if not data.get(key):
            problem('"%s" is missing.' % key)
    if not (data.get('areas') or data.get('classes') or data.get('metrics')):
        problem('Give at least one of "areas", "classes" and "metrics".')
    if data.get('areas'):
        check_boxes('areas', data['areas'], ('col', 'row'))
    if data.get('classes'):
        boxes = check_boxes('classes', data['classes'], ('col',))
        for link in data['classes'].get('links') or []:
            label = '%s -> %s' % (link.get('from'), link.get('to'))
            for key in ('kind', 'kindBefore'):
                if key in link and link[key] not in LINK_KINDS:
                    problem('classes: link %s has %s "%s"; use one of %s.' % (label, key, link[key], ', '.join(LINK_KINDS)))
            if 'kind' not in link:
                problem('classes: link %s needs a "kind".' % label)
            if link.get('from') not in boxes or link.get('to') not in boxes:
                continue
            first, last = boxes[link['from']].get('col'), boxes[link['to']].get('col')
            if not isinstance(first, int) or not isinstance(last, int):
                continue
            if link.get('kind') == 'inherit' and first != last:
                problem('classes: %s inherits from %s, so both go in the same column, one above the other.' % (link['from'], link['to']))
            if link.get('kind') in ('comp', 'agg', 'assoc', 'dep') and first >= last:
                problem('classes: link %s must run left to right; put %s in a column right of %s.' % (label, link['to'], link['from']))
    for unit in data.get('metrics') or []:
        name = unit.get('unit', '(no unit name)')
        if not unit.get('unit') or not unit.get('level'):
            problem('metrics: every card needs "unit" and "level" (%s).' % name)
        if not unit.get('ratings'):
            problem('metrics: %s has no ratings.' % name)
        for rating in unit.get('ratings') or []:
            if len(rating) != 3:
                problem('metrics: %s has a rating that is not [metric, level, reason].' % name)
                continue
            metric, level, reason = rating
            if metric not in METRICS:
                problem('metrics: %s uses "%s", which is not a metric. The metrics are %s.' % (name, metric, ', '.join(METRICS)))
            elif level not in METRICS[metric][2]:
                problem('metrics: %s rates %s as "%s"; its levels are %s.' % (name, metric, level, ', '.join(METRICS[metric][2])))
            if not str(reason).strip():
                problem('metrics: %s gives no reason for %s.' % (name, metric))


# ------------------------------------------------------------------ putting it in the artifact

def strip_old(page):
    page = re.sub(r'/\* report:css \*/.*?/\* /report:css \*/\n', '', page, flags=re.S)
    for name in ('nav', 'page', 'script'):
        page = re.sub(r'<!-- report:%s -->.*?<!-- /report:%s -->\n*' % (name, name), '', page, flags=re.S)
    return page


def place(page, report):
    status, note_line = '  <section class="status"', '  <p class="note-line" id="note"'
    for anchor, what in ((status, 'the status bar'), (note_line, 'the note line'), ('</style>', 'the style block')):
        if page.count(anchor) < 1:
            problem('The artifact has no %s; it was not made from the ticket-artifact template.' % what)
    if '{{' in page:
        problem('The artifact still has unfilled {{placeholders}}. Fill the ticket page first.')
    if problems:
        return page
    at = page.index('</style>')
    page = page[:at] + CSS + page[at:]
    page = page.replace(status, NAV + status, 1)
    page = page.replace(note_line, report + note_line, 1)
    return page.rstrip() + '\n' + SCRIPT


def fail():
    print('%d problem%s:' % (len(problems), '' if len(problems) == 1 else 's'), file=sys.stderr)
    for text in problems:
        print('  ' + text, file=sys.stderr)
    sys.exit(1)


def main():
    parser = argparse.ArgumentParser(description='Add or replace the Report page of a ticket artifact.')
    parser.add_argument('--data', required=True, help='the report data file (JSON)')
    parser.add_argument('--html', help="the artifact's scratch copy, changed in place")
    parser.add_argument('--check', action='store_true', help='check the data and lay out the diagrams, write nothing')
    args = parser.parse_args()
    if not args.check and not args.html:
        parser.error('give --html, or --check to only check the data')
    with open(args.data, encoding='utf-8') as file:
        data = json.load(file)
    check(data)
    if problems:
        fail()
    report = report_html(data)
    if problems:
        fail()
    if args.check:
        print('Data is fine: %d tabs.' % report.count('role="tab"'))
        return
    with open(args.html, encoding='utf-8') as file:
        page = place(strip_old(file.read()), report)
    if problems:
        fail()
    with open(args.html, 'w', encoding='utf-8') as file:
        file.write(page)
    print('Report page written to %s (%d tabs). Link to it with #report.' % (args.html, report.count('role="tab"')))


if __name__ == '__main__':
    main()
