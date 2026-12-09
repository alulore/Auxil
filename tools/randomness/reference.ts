// Independent TypeScript re-implementation of Auxil.Randomness, using BigInt with 64-bit masks.
// Run with: bun tools/randomness/reference.ts
// The C# test CrossLanguageTests asserts exactly this output.

const MASK = (1n << 64n) - 1n;
const GAMMA = 0x9e3779b97f4a7c15n;
const NUMBER_SALT = 0xd1b54a32d192ed03n;

const u64 = (x: bigint): bigint => BigInt.asUintN(64, x);

function finalize(z: bigint): bigint {
	z = u64((z ^ (z >> 30n)) * 0xbf58476d1ce4e5b9n);
	z = u64((z ^ (z >> 27n)) * 0x94d049bb133111ebn);
	return z ^ (z >> 31n);
}

const draw = (seed: bigint, position: bigint): bigint =>
	finalize(u64(seed + (position + 1n) * GAMMA));

function hashText(s: string): bigint {
	let h = 14695981039346656037n;
	for (let i = 0; i < s.length; i++) {
		h ^= BigInt(s.charCodeAt(i));
		h = u64(h * 1099511628211n);
	}
	return finalize(h ^ BigInt(s.length));
}

const partOfNumber = (v: bigint): bigint => finalize(u64(v) ^ NUMBER_SALT);
const rotl17 = (x: bigint): bigint => ((x << 17n) | (x >> 47n)) & MASK;
const combine = (seed: bigint, part: bigint): bigint => finalize(rotl17(seed) ^ part);

type Part = string | bigint;
const partBits = (p: Part): bigint => (typeof p === "string" ? hashText(p) : partOfNumber(p));
const at = (seed: bigint, ...parts: Part[]): bigint =>
	parts.reduce((s, p) => combine(s, partBits(p)), seed);

class Dice {
	position = 0n;
	constructor(readonly seed: bigint) {}
	bits(): bigint {
		return draw(this.seed, this.position++);
	}
	// Double() scaled by 2^53, which is an exact integer.
	double53(): bigint {
		return this.bits() >> 11n;
	}
	range(min: bigint, max: bigint): bigint {
		const range = max - min;
		let m = this.bits() * range;
		let low = m & MASK;
		if (low < range) {
			const threshold = u64(-range) % range;
			while (low < threshold) {
				m = this.bits() * range;
				low = m & MASK;
			}
		}
		return min + (m >> 64n);
	}
	// Bell(0, 1) scaled by 2^32, which is an exact integer: sum - 6 * 2^32.
	bell32(): bigint {
		let sum = 0n;
		for (let i = 0; i < 6; i++) {
			const b = this.bits();
			sum += (b >> 32n) + (b & 0xffffffffn);
		}
		return sum - 6n * 4294967296n;
	}
}

const lines: string[] = [];
const add = (label: string, value: bigint | string) => lines.push(`${label}=${value}`);

const porth = hashText("Porthkennack");
add("from.Porthkennack", porth);
add("at.Porthkennack.maren.storm.12", at(porth, "maren", "storm", 12n));
add("from.CafeFish", hashText("Café \u{1F41F}"));
add("at.text12", at(7n, "12"));
add("at.num12", at(7n, 12n));
add("at.neg1", at(7n, -1n));
add("at.longMin", at(7n, -(1n << 63n)));
add("at.mixed", at(hashText("world"), "villager", 3n, "hp", -250n, "Café"));
add("at.order.ab", at(7n, "a", 2n));
add("at.order.ba", at(7n, 2n, "a"));
add("at.split.ab_c", at(7n, "ab", "c"));
add("at.split.a_bc", at(7n, "a", "bc"));

const bits = new Dice(42n);
for (let i = 0; i < 3; i++) add(`bits42.${i}`, bits.bits());

const doubles = new Dice(42n);
const ranges = new Dice(42n);
const bells = new Dice(42n);
for (let i = 0; i < 20; i++) {
	add(`double53.${i}`, doubles.double53());
	add(`range1_7.${i}`, ranges.range(1n, 7n));
	add(`bell32.${i}`, bells.bell32());
}

const keyed = new Dice(at(porth, "maren", 12n));
for (let i = 0; i < 5; i++) add(`keyedRange.${i}`, keyed.range(-1000n, 1000n));

console.log(lines.join("\n"));
