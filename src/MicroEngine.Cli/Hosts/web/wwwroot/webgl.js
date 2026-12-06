// MicroEngine's browser tier-1 graphics device (MicroEngine.Graphics.WebGL, ADR 0086): the WebGL 2 side of WebGlDevice.
// The .NET side validates and encodes each command list into integers plus one payload (WebGlCommands); this file
// keeps the WebGL objects behind the integer ids it is given and executes the lists. Conventions shared with the
// shaders `microengine shaders` writes (GLSL ES 3.00): uniform blocks are vec4 arrays me_v<slot> / me_f<slot>,
// textures are samplers me_t<slot>, and vertex shaders flip y, so every framebuffer holds the image top row first;
// viewports, scissors, texture rows and reads use the contract's coordinates unchanged, and the surface is copied to
// the canvas upside down.

const BEGIN_PASS = 1, END_PASS = 2, SET_VIEWPORT = 3, SET_SCISSOR = 4, SET_PIPELINE = 5, SET_TEXTURE = 6, SET_VERTICES = 7,
  SET_INDICES = 8, SET_UNIFORMS = 9, DRAW = 10, DRAW_INDEXED = 11, UPDATE_BUFFER = 12, UPDATE_TEXTURE = 13, GENERATE_MIPMAPS = 14;

// TextureFormat, in the contract's order: [internal format, format, type, bytes per pixel] (null: not offered).
function textureFormats(gl) {
  return [
    [gl.RGBA8, gl.RGBA, gl.UNSIGNED_BYTE, 4],            // Rgba8Unorm
    [gl.SRGB8_ALPHA8, gl.RGBA, gl.UNSIGNED_BYTE, 4],     // Rgba8UnormSrgb
    null,                                                // Bgra8Unorm
    [gl.R8, gl.RED, gl.UNSIGNED_BYTE, 1],                // R8Unorm
    [gl.RG8, gl.RG, gl.UNSIGNED_BYTE, 2],                // Rg8Unorm
    [gl.RGBA16F, gl.RGBA, gl.HALF_FLOAT, 8],             // Rgba16Float
    null, null, null,                                    // Bc7, Etc2Rgba8, Astc4x4
    [gl.DEPTH_COMPONENT16], [gl.DEPTH24_STENCIL8], [gl.DEPTH_COMPONENT32F], // D16Unorm, D24UnormS8, D32Float
  ];
}

export function createWebGlImports(canvas) {
  let gl = null, formats = null, vao = null;
  const objects = new Map();
  // Uniform data persist for the rest of the list once set (the contract), per stage and slot; programs remember
  // which version of each they were given, because WebGL keeps uniform values per program.
  const uniforms = [new Map(), new Map()];
  let uniformVersion = 0;

  const factor = f => [gl.ZERO, gl.ONE, gl.SRC_COLOR, gl.ONE_MINUS_SRC_COLOR, gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA,
    gl.DST_COLOR, gl.ONE_MINUS_DST_COLOR, gl.DST_ALPHA, gl.ONE_MINUS_DST_ALPHA][f];
  const blendOp = o => [gl.FUNC_ADD, gl.FUNC_SUBTRACT, gl.FUNC_REVERSE_SUBTRACT, gl.MIN, gl.MAX][o];
  const compare = c => [gl.NEVER, gl.LESS, gl.EQUAL, gl.LEQUAL, gl.GREATER, gl.NOTEQUAL, gl.GEQUAL, gl.ALWAYS][c];
  const wrap = a => [gl.CLAMP_TO_EDGE, gl.REPEAT, gl.MIRRORED_REPEAT][a];
  const bytes = view => view.length ? view.slice() : null;

  function start() {
    gl = canvas.getContext('webgl2', { alpha: false, antialias: false, depth: false, stencil: false, premultipliedAlpha: false, preserveDrawingBuffer: false });
    if (!gl) return '';
    formats = textureFormats(gl);
    vao = gl.createVertexArray();
    gl.bindVertexArray(vao);
    gl.pixelStorei(gl.UNPACK_ALIGNMENT, 1);
    gl.pixelStorei(gl.PACK_ALIGNMENT, 1);
    const floatTargets = !!(gl.getExtension('EXT_color_buffer_float') || gl.getExtension('EXT_color_buffer_half_float'));
    const info = gl.getExtension('WEBGL_debug_renderer_info');
    const renderer = info ? String(gl.getParameter(info.UNMASKED_RENDERER_WEBGL) || '') : '';
    const vectors = Math.min(gl.getParameter(gl.MAX_VERTEX_UNIFORM_VECTORS), gl.getParameter(gl.MAX_FRAGMENT_UNIFORM_VECTORS));
    return `${gl.getParameter(gl.MAX_TEXTURE_SIZE)}|${vectors * 16}|${floatTargets ? 1 : 0}|${renderer.replaceAll('|', '/')}`;
  }

  function pixelsFor(format, data) {
    if (!data) return null;
    return format[2] === gl.HALF_FLOAT ? new Uint16Array(data.buffer, data.byteOffset, data.byteLength / 2) : data;
  }

  function texture(id, format, width, height, levels, view) {
    const f = formats[format], t = gl.createTexture();
    gl.bindTexture(gl.TEXTURE_2D, t);
    gl.texStorage2D(gl.TEXTURE_2D, levels, f[0], width, height);
    const data = bytes(view);
    if (data) gl.texSubImage2D(gl.TEXTURE_2D, 0, 0, 0, width, height, f[1], f[2], pixelsFor(f, data));
    objects.set(id, { kind: 'texture', handle: t, format: f });
  }

  function target(id, colorId, width, height, depthFormat) {
    const fb = gl.createFramebuffer();
    gl.bindFramebuffer(gl.FRAMEBUFFER, fb);
    gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, objects.get(colorId).handle, 0);
    let depth = null, attachment = 0;
    if (depthFormat >= 0) {
      depth = gl.createRenderbuffer();
      gl.bindRenderbuffer(gl.RENDERBUFFER, depth);
      gl.renderbufferStorage(gl.RENDERBUFFER, formats[depthFormat][0], width, height);
      attachment = depthFormat === 10 ? gl.DEPTH_STENCIL_ATTACHMENT : gl.DEPTH_ATTACHMENT;
      gl.framebufferRenderbuffer(gl.FRAMEBUFFER, attachment, gl.RENDERBUFFER, depth);
    }
    const status = gl.checkFramebufferStatus(gl.FRAMEBUFFER);
    gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    if (status !== gl.FRAMEBUFFER_COMPLETE) throw new Error(`WebGL framebuffer ${width}x${height} is incomplete (0x${status.toString(16)})`);
    objects.set(id, { kind: 'target', handle: fb, depth, attachment, color: colorId, width, height });
  }

  function sampler(id, min, mag, mip, u, v) {
    const s = gl.createSampler();
    const minFilter = min === 1 ? (mip === 1 ? gl.LINEAR_MIPMAP_LINEAR : gl.LINEAR_MIPMAP_NEAREST) : (mip === 1 ? gl.NEAREST_MIPMAP_LINEAR : gl.NEAREST_MIPMAP_NEAREST);
    gl.samplerParameteri(s, gl.TEXTURE_MIN_FILTER, minFilter);
    gl.samplerParameteri(s, gl.TEXTURE_MAG_FILTER, mag === 1 ? gl.LINEAR : gl.NEAREST);
    gl.samplerParameteri(s, gl.TEXTURE_WRAP_S, wrap(u));
    gl.samplerParameteri(s, gl.TEXTURE_WRAP_T, wrap(v));
    objects.set(id, { kind: 'sampler', handle: s });
  }

  function buffer(id, size, index) {
    const b = gl.createBuffer(), bindTarget = index ? gl.ELEMENT_ARRAY_BUFFER : gl.ARRAY_BUFFER;
    gl.bindBuffer(bindTarget, b);
    gl.bufferData(bindTarget, size, gl.DYNAMIC_DRAW);
    objects.set(id, { kind: 'buffer', handle: b, target: bindTarget });
  }

  function shader(id, stage, source) {
    const s = gl.createShader(stage === 0 ? gl.VERTEX_SHADER : gl.FRAGMENT_SHADER);
    gl.shaderSource(s, source);
    gl.compileShader(s);
    if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) {
      const log = gl.getShaderInfoLog(s) || 'no log';
      gl.deleteShader(s);
      return log;
    }
    objects.set(id, { kind: 'shader', handle: s });
    return '';
  }

  function program(id, vertexId, fragmentId, stateView) {
    const state = stateView.slice();
    const p = gl.createProgram();
    gl.attachShader(p, objects.get(vertexId).handle);
    gl.attachShader(p, objects.get(fragmentId).handle);
    gl.linkProgram(p);
    if (!gl.getProgramParameter(p, gl.LINK_STATUS)) {
      const log = gl.getProgramInfoLog(p) || 'no log';
      gl.deleteProgram(p);
      return log;
    }
    gl.useProgram(p);
    // Uniform blocks become arrays (me_v0, me_f0...); samplers read the texture unit of their slot.
    const slots = [[], []];
    for (let stage = 0; stage < 2; stage++)
      for (let slot = 0; slot < state[13 + stage]; slot++)
        slots[stage].push(gl.getUniformLocation(p, `${stage === 0 ? 'me_v' : 'me_f'}${slot}`));
    for (let slot = 0; slot < state[15]; slot++) {
      const location = gl.getUniformLocation(p, `me_t${slot}`);
      if (location) gl.uniform1i(location, slot);
    }
    const attributes = [];
    for (let i = 0; i < state[17]; i++) attributes.push([state[18 + 3 * i], state[19 + 3 * i], state[20 + 3 * i]]);
    objects.set(id, {
      kind: 'program', handle: p, builtIn: state[0] === 1,
      blend: state[1] === 1, blendState: [factor(state[2]), factor(state[3]), blendOp(state[4]), factor(state[5]), factor(state[6]), blendOp(state[7])],
      depthTest: state[8] === 1, depthWrite: state[9] === 1, compare: compare(state[10]),
      cull: state[11], front: state[12], slots, seen: [new Map(), new Map()], projection: null,
      stride: state[16], attributes,
    });
    return '';
  }

  function remove(id) {
    const o = objects.get(id);
    if (!o) return;
    objects.delete(id);
    switch (o.kind) {
      case 'texture': gl.deleteTexture(o.handle); break;
      case 'target': gl.deleteFramebuffer(o.handle); if (o.depth) gl.deleteRenderbuffer(o.depth); break;
      case 'sampler': gl.deleteSampler(o.handle); break;
      case 'buffer': gl.deleteBuffer(o.handle); break;
      case 'shader': gl.deleteShader(o.handle); break;
      case 'program': gl.deleteProgram(o.handle); break;
    }
  }

  // The pass being executed.
  let pass = null, program_ = null, vertices = null, indices = null, indexSize = 2, viewport = null, scissorEmpty = false;
  let enabledAttributes = 0, boundLayout = null;

  function applyProgram(p) {
    gl.useProgram(p.handle);
    if (p.blend) {
      gl.enable(gl.BLEND);
      const b = p.blendState;
      gl.blendFuncSeparate(b[0], b[1], b[3], b[4]);
      gl.blendEquationSeparate(b[2], b[5]);
    } else gl.disable(gl.BLEND);
    // WebGL writes depth only with the test on: a write without a test is a test that always passes.
    if (p.depthTest || p.depthWrite) {
      gl.enable(gl.DEPTH_TEST);
      gl.depthFunc(p.depthTest ? p.compare : gl.ALWAYS);
      gl.depthMask(p.depthWrite);
    } else gl.disable(gl.DEPTH_TEST);
    if (p.cull === 0) gl.disable(gl.CULL_FACE);
    else {
      gl.enable(gl.CULL_FACE);
      gl.cullFace(p.cull === 1 ? gl.FRONT : gl.BACK);
    }
    // The shaders flip y, which reverses the winding as WebGL sees it.
    gl.frontFace(p.front === 0 ? gl.CW : gl.CCW);
    boundLayout = null;
  }

  function bindAttributes(baseVertex) {
    // One vertex buffer in slot 0; a base vertex moves the attributes instead (WebGL 2 has no base-vertex draws).
    const p = program_, key = vertices * 1e6 + baseVertex;
    if (boundLayout === key) return;
    gl.bindBuffer(gl.ARRAY_BUFFER, objects.get(vertices).handle);
    let wanted = 0;
    for (const [location, format, offset] of p.attributes) {
      wanted |= 1 << location;
      const at = offset + baseVertex * p.stride;
      if (format === 4) gl.vertexAttribPointer(location, 4, gl.UNSIGNED_BYTE, true, p.stride, at);
      else gl.vertexAttribPointer(location, format + 1, gl.FLOAT, false, p.stride, at);
    }
    for (let location = 0; location < 16; location++) {
      const bit = 1 << location;
      if ((wanted & bit) && !(enabledAttributes & bit)) gl.enableVertexAttribArray(location);
      else if (!(wanted & bit) && (enabledAttributes & bit)) gl.disableVertexAttribArray(location);
    }
    enabledAttributes = wanted;
    boundLayout = key;
  }

  function applyUniforms() {
    const p = program_;
    if (p.builtIn) {
      // The built-in pipeline's positions are pixels from the viewport's origin, y down: the projection
      // Matrix4x4.CreateOrthographicOffCenter(0, width, height, 0, 0, 1) in System.Numerics' memory order.
      const w = viewport[2], h = viewport[3];
      if (!p.projection || p.projection[0] !== w || p.projection[1] !== h) {
        gl.uniform4fv(p.slots[0][0], new Float32Array([2 / w, 0, 0, 0, 0, -2 / h, 0, 0, 0, 0, -1, 0, -1, 1, 0, 1]));
        p.projection = [w, h];
      }
      return;
    }
    for (let stage = 0; stage < 2; stage++) {
      const locations = p.slots[stage];
      for (let slot = 0; slot < locations.length; slot++) {
        const data = uniforms[stage].get(slot);
        if (!data || !locations[slot] || p.seen[stage].get(slot) === data.version) continue;
        gl.uniform4fv(locations[slot], data.values);
        p.seen[stage].set(slot, data.version);
      }
    }
  }

  function beginPass(targetId, load, r, g, b, a, depthId, depthLoad, clearDepth) {
    const t = objects.get(targetId);
    gl.bindFramebuffer(gl.FRAMEBUFFER, t.handle);
    pass = t;
    // A depth buffer of another target is attached for the pass (and the target's own put back at its end).
    if (depthId !== 0 && depthId !== targetId) {
      const d = objects.get(depthId);
      gl.framebufferRenderbuffer(gl.FRAMEBUFFER, d.attachment, gl.RENDERBUFFER, d.depth);
      pass = { ...t, borrowed: d };
    }
    viewport = [0, 0, t.width, t.height];
    gl.viewport(0, 0, t.width, t.height);
    gl.disable(gl.SCISSOR_TEST);
    scissorEmpty = false;
    program_ = null; vertices = null; indices = null; boundLayout = null;
    let mask = 0;
    if (load === 1) { gl.colorMask(true, true, true, true); gl.clearColor(r, g, b, a); mask |= gl.COLOR_BUFFER_BIT; }
    if (depthId !== 0 && depthLoad === 1) { gl.depthMask(true); gl.clearDepth(clearDepth); mask |= gl.DEPTH_BUFFER_BIT; }
    if (mask) gl.clear(mask);
  }

  function endPass() {
    if (pass?.borrowed) {
      gl.framebufferRenderbuffer(gl.FRAMEBUFFER, pass.borrowed.attachment, gl.RENDERBUFFER, null);
      if (pass.depth) gl.framebufferRenderbuffer(gl.FRAMEBUFFER, pass.attachment, gl.RENDERBUFFER, pass.depth);
    }
    pass = null;
  }

  function submit(commandView, payloadView) {
    const c = commandView.slice(), payload = payloadView.length ? payloadView.slice() : new Uint8Array(0);
    const f32 = new Float32Array(1), i32 = new Int32Array(f32.buffer);
    const float = bits => { i32[0] = bits; return f32[0]; };
    for (let i = 0; i < c.length;) {
      switch (c[i++]) {
        case BEGIN_PASS:
          beginPass(c[i], c[i + 1], float(c[i + 2]), float(c[i + 3]), float(c[i + 4]), float(c[i + 5]), c[i + 6], c[i + 7], float(c[i + 8]));
          i += 9;
          break;
        case END_PASS: endPass(); break;
        case SET_VIEWPORT:
          viewport = [c[i], c[i + 1], c[i + 2], c[i + 3]];
          gl.viewport(c[i], c[i + 1], c[i + 2], c[i + 3]);
          i += 4;
          break;
        case SET_SCISSOR:
          scissorEmpty = c[i + 2] <= 0 || c[i + 3] <= 0; // an empty scissor draws nothing
          if (!scissorEmpty) { gl.enable(gl.SCISSOR_TEST); gl.scissor(c[i], c[i + 1], c[i + 2], c[i + 3]); }
          i += 4;
          break;
        case SET_PIPELINE:
          program_ = objects.get(c[i++]);
          applyProgram(program_);
          break;
        case SET_TEXTURE:
          gl.activeTexture(gl.TEXTURE0 + c[i]);
          gl.bindTexture(gl.TEXTURE_2D, objects.get(c[i + 1]).handle);
          gl.bindSampler(c[i], objects.get(c[i + 2]).handle);
          i += 3;
          break;
        case SET_VERTICES: vertices = c[i++]; boundLayout = null; break;
        case SET_INDICES:
          indices = c[i];
          indexSize = c[i + 1];
          gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, objects.get(indices).handle);
          i += 2;
          break;
        case SET_UNIFORMS: {
          const stage = c[i], slot = c[i + 1], offset = c[i + 2], length = c[i + 3];
          i += 4;
          // vec4 arrays take whole vec4s: a block whose size is not a multiple of 16 bytes is padded with zeros.
          const values = new Float32Array(Math.ceil(length / 16) * 4);
          new Uint8Array(values.buffer).set(payload.subarray(offset, offset + length));
          uniforms[stage].set(slot, { values, version: ++uniformVersion });
          break;
        }
        case DRAW: {
          const count = c[i], instances = c[i + 1], first = c[i + 2];
          i += 3;
          if (scissorEmpty) break;
          bindAttributes(0);
          applyUniforms();
          if (instances > 1) gl.drawArraysInstanced(gl.TRIANGLES, first, count, instances);
          else gl.drawArrays(gl.TRIANGLES, first, count);
          break;
        }
        case DRAW_INDEXED: {
          const count = c[i], instances = c[i + 1], first = c[i + 2], baseVertex = c[i + 3];
          i += 4;
          if (scissorEmpty) break;
          bindAttributes(baseVertex);
          applyUniforms();
          const type = indexSize === 4 ? gl.UNSIGNED_INT : gl.UNSIGNED_SHORT;
          if (instances > 1) gl.drawElementsInstanced(gl.TRIANGLES, count, type, first * indexSize, instances);
          else gl.drawElements(gl.TRIANGLES, count, type, first * indexSize);
          break;
        }
        case UPDATE_BUFFER: {
          const b = objects.get(c[i]);
          gl.bindBuffer(b.target, b.handle);
          gl.bufferSubData(b.target, c[i + 1], payload, c[i + 2], c[i + 3]);
          if (b.target === gl.ARRAY_BUFFER) boundLayout = null;
          else if (indices !== null) gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, objects.get(indices).handle);
          i += 4;
          break;
        }
        case UPDATE_TEXTURE: {
          const t = objects.get(c[i]), f = t.format;
          const data = payload.slice(c[i + 5], c[i + 5] + c[i + 6]);
          gl.bindTexture(gl.TEXTURE_2D, t.handle);
          gl.texSubImage2D(gl.TEXTURE_2D, 0, c[i + 1], c[i + 2], c[i + 3], c[i + 4], f[1], f[2], pixelsFor(f, data));
          i += 7;
          break;
        }
        case GENERATE_MIPMAPS:
          gl.bindTexture(gl.TEXTURE_2D, objects.get(c[i++]).handle);
          gl.generateMipmap(gl.TEXTURE_2D);
          break;
        default:
          throw new Error(`webgl.js: unknown command ${c[i - 1]} at ${i - 1}`);
      }
    }
  }

  function read(targetId, x, y, width, height, format, destination) {
    const t = objects.get(targetId);
    gl.bindFramebuffer(gl.FRAMEBUFFER, t.handle);
    if (format === 5) {
      // 16-bit float targets read as 32-bit floats (EXT_color_buffer_float) and are packed back to halves.
      const floats = new Float32Array(width * height * 4);
      gl.readPixels(x, y, width, height, gl.RGBA, gl.FLOAT, floats);
      const halves = new Uint16Array(floats.length);
      for (let k = 0; k < floats.length; k++) halves[k] = toHalf(floats[k]);
      destination.set(new Uint8Array(halves.buffer));
    } else {
      const rgba = new Uint8Array(width * height * 4);
      gl.readPixels(x, y, width, height, gl.RGBA, gl.UNSIGNED_BYTE, rgba);
      const channels = format === 3 ? 1 : format === 4 ? 2 : 4;
      if (channels === 4) destination.set(rgba);
      else {
        const packed = new Uint8Array(width * height * channels);
        for (let p = 0; p < width * height; p++) for (let ch = 0; ch < channels; ch++) packed[p * channels + ch] = rgba[p * 4 + ch];
        destination.set(packed);
      }
    }
    gl.bindFramebuffer(gl.FRAMEBUFFER, null);
  }

  function present(targetId, width, height) {
    // The surface holds the image top row first; the canvas shows row 0 at the bottom.
    gl.bindFramebuffer(gl.READ_FRAMEBUFFER, objects.get(targetId).handle);
    gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, null);
    gl.disable(gl.SCISSOR_TEST);
    gl.blitFramebuffer(0, 0, width, height, 0, gl.drawingBufferHeight, gl.drawingBufferWidth, 0, gl.COLOR_BUFFER_BIT, gl.NEAREST);
    gl.bindFramebuffer(gl.READ_FRAMEBUFFER, null);
  }

  return { start, texture, target, sampler, buffer, shader, program, remove, submit, read, present };
}

const halfView = new DataView(new ArrayBuffer(4));
function toHalf(value) {
  halfView.setFloat32(0, value);
  const x = halfView.getUint32(0);
  const sign = (x >>> 16) & 0x8000, exponent = (x >>> 23) & 0xff, mantissa = x & 0x7fffff;
  if (exponent === 0xff) return sign | 0x7c00 | (mantissa ? 0x200 : 0);
  const e = exponent - 127 + 15;
  if (e >= 0x1f) return sign | 0x7c00;
  if (e <= 0) {
    if (e < -10) return sign;
    const m = (mantissa | 0x800000) >> (1 - e);
    return sign | ((m + 0x1000) >> 13);
  }
  return sign | (e << 10) | ((mantissa + 0x1000) >> 13);
}
