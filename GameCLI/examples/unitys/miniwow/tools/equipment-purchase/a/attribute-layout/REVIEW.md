# Local attribute-feedback bounds repair

R's real1080 screenshot showed the original source n9.x64/Power.x89 combined with the newly widened340/300 source-unit rectangles extending to screen right1181. This was an error in the necessary local attribute-display difference, not a reason to change the world mount, camera or global UI scale.

The isolated patch changes only the attribute feedback subtree in the current native author: root305×160, background x64/y39/240×120, Text x84/y38/210×112 (all source units, multiplied by the existing1.5). Original HanYiJingKai26, color, outline and badge remain. Width stays within the original305-wide source component; height expands for three complete attribute rows. M owns the already updated product source-table text using actual newlines: 攻击 {0}→{1}\n生命 {2}→{3}\n护甲 {4}→{5}.

At R's measured root screenx575.9, background right is1031.9 and text right1016.9; source outline2 becomes3canvas pixels, so the text's visible right is approximately1019.9, leaving about60pixels before1080. The text source right294 and background right304 are both less than root width305. Text source bottom150 and background bottom159 are within root height160. This is a local rectangle change; no camera clamp, global translation, font reduction or removed values.

`geometry-check.json` records the static bounds and earlier font pre-screen. The real HanYi font at39canvas pixels measured a longest current-config line of313pixels, so the315pixel Text width avoids the extra wrap that would occur at200source width300pixels. This Pillow measurement is not a Unity TextGenerator or video acceptance claim. Do not repeat a wider offline matrix; M/R handle the changed native candidate.

R's focused expectation at1080×1920 and1080×2400: three explicit rows, each complete, no automatic fourth row/truncation, original font unchanged, original2-second phase then complete4-second equipment bubble. Actual projected world-root position may vary with the camera; check the visible Text/outline against the current real safe-area edge and background against the viewport, retaining the same local geometry. If the safe-area test has a right inset, use its actual edge; the captured pose leaves about60pixels of Text margin. No new claim of all-camera-position safety is made from the capturedx575.9 alone.

Patch SHA256 `3b3a02fe2c7fdbd246d3296520114e9d65eeb8bf2439f2f82e8be26ad83968b3`. A changed no formal file and performed no Unity operation. M applies only this hunk with the other collected fixes; R retains exclusive Editor ownership until explicit handoff.
