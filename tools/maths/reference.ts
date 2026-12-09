// Independent TypeScript re-implementation of Auxil.Maths.ExactMath in plain JavaScript numbers.
// JavaScript numbers are IEEE 754 doubles with exactly rounded + - * / and Math.floor/abs/sqrt, so the
// results must match the C# bits exactly. Run with: bun tools/maths/reference.ts
// The C# test ExactMathCrossLanguageTests asserts exactly this output.

const buffer = new DataView(new ArrayBuffer(8));

function toBits(x: number): bigint {
	buffer.setFloat64(0, x);
	return buffer.getBigUint64(0);
}

function fromBits(bits: bigint): number {
	buffer.setBigUint64(0, BigInt.asUintN(64, bits));
	return buffer.getFloat64(0);
}

const MANTISSA_MASK = 0xfffffffffffffn;
const ONE_BITS = 0x3ff0000000000000n;

const isNegative = (x: number): boolean => x < 0 || Object.is(x, -0);
const copySign = (magnitude: number, sign: number): number =>
	isNegative(sign) ? -Math.abs(magnitude) : Math.abs(magnitude);
const isInfinity = (x: number): boolean => x === Infinity || x === -Infinity;

// Double-double transforms.
const SPLITTER = 134217729.0;
let err = 0;

function twoSum(a: number, b: number): number {
	const sum = a + b;
	const virtualB = sum - a;
	err = a - (sum - virtualB) + (b - virtualB);
	return sum;
}

function fastTwoSum(a: number, b: number): number {
	const sum = a + b;
	err = b - (sum - a);
	return sum;
}

function twoProduct(a: number, b: number): number {
	const product = a * b;
	const aScaled = SPLITTER * a;
	const aHigh = aScaled - (aScaled - a);
	const aLow = a - aHigh;
	const bScaled = SPLITTER * b;
	const bHigh = bScaled - (bScaled - b);
	const bLow = b - bHigh;
	err = aHigh * bHigh - product + aHigh * bLow + aLow * bHigh + aLow * bLow;
	return product;
}

function polynomial(c: number[], x: number): number {
	let sum = c[c.length - 1];
	for (let i = c.length - 2; i >= 0; i--) {
		sum = sum * x + c[i];
	}
	return sum;
}

const powerOfTwo = (e: number): number => fromBits(BigInt(e + 1023) << 52n);
const TWO_POW_1023 = 8.98846567431158e307;
const TWO_POW_MINUS_1000 = 9.332636185032189e-302;

function scaleExact(value: number, exponent: number): number {
	if (exponent > 1023) {
		return value * TWO_POW_1023 * powerOfTwo(Math.min(exponent - 1023, 1023));
	}
	if (exponent < -1000) {
		return value * TWO_POW_MINUS_1000 * powerOfTwo(Math.max(exponent + 1000, -1022));
	}
	return value * powerOfTwo(exponent);
}

// Exp, Exp2.
const INV_LN2 = 1.4426950408889634;
const LN2_A = 0.6931471805598903;
const LN2_B = 5.49792301870721e-14;
const LN2_C = 1.1612227229362532e-26;
const LN2_HIGH = 0.6931471805599453;
const LN2_LOW = 2.3190468138462996e-17;
const EXP_TAIL = [
	0.16666666666666666, 0.041666666666666664, 0.008333333333333333, 0.001388888888888889,
	0.0001984126984126984, 2.48015873015873e-5, 2.7557319223985893e-6, 2.755731922398589e-7,
	2.505210838544172e-8, 2.08767569878681e-9, 1.6059043836821613e-10, 1.1470745597729725e-11,
	7.647163731819816e-13, 4.779477332387385e-14,
];

function expOfReduced(high: number, low: number): number {
	const squareHigh = twoProduct(high, high);
	const squareError = err;
	const halfSquare = squareHigh * 0.5;
	const tail = high * high * high * polynomial(EXP_TAIL, high);
	const sum = twoSum(high, halfSquare);
	const sumError = err;
	const rest = sumError + (squareError * 0.5 + high * low) + low + tail;
	const onePlus = twoSum(1.0, sum);
	const onePlusError = err;
	return onePlus + (onePlusError + rest);
}

function expOfParts(high: number, low: number): number {
	const whole = Math.floor(high * INV_LN2 + 0.5);
	const reduced = high - whole * LN2_A;
	let sum = twoSum(reduced, -(whole * LN2_B));
	const rest = err - whole * LN2_C + low;
	sum = fastTwoSum(sum, rest);
	const restLow = err;
	return scaleExact(expOfReduced(sum, restLow), whole);
}

function exp(x: number): number {
	if (Number.isNaN(x)) return x;
	if (x > 710.0) return Infinity;
	return x < -746.0 ? 0.0 : expOfParts(x, 0.0);
}

function exp2(x: number): number {
	if (Number.isNaN(x)) return x;
	if (x >= 1024.0) return Infinity;
	if (x < -1080.0) return 0.0;
	const whole = Math.floor(x + 0.5);
	const rest = x - whole;
	let high = twoProduct(rest, LN2_HIGH);
	let error = err;
	error += rest * LN2_LOW;
	high = fastTwoSum(high, error);
	const low = err;
	return scaleExact(expOfReduced(high, low), whole);
}

// Log, Log2.
const LOG2E_HIGH = 1.4426950408889634;
const LOG2E_LOW = 2.0355273740931033e-17;
const TWO_POW_54 = 18014398509481984.0;
const SMALLEST_NORMAL = 2.2250738585072014e-308;
const LOG_SERIES = [
	0.3333333333333333, 0.2, 0.14285714285714285, 0.1111111111111111, 0.09090909090909091,
	0.07692307692307693,
];
const LOG_TABLE_HIGH = [
	-0.2876820724517809, -0.2076393647782445, -0.13353139262452263, -0.06453852113757118, 0.0,
	0.06062462181643484, 0.11778303565638346, 0.17185025692665923, 0.22314355131420976,
	0.27193371548364176, 0.3184537311185346, 0.3629054936893685, 0.4054651081081644,
];
const LOG_TABLE_LOW = [
	-2.607160616442564e-17, -1.2053243216686129e-17, 3.664457663660085e-18, 6.470486661692933e-18,
	0.0, 2.6424025938726934e-18, -1.1971685747593677e-18, -6.0224538210113705e-18,
	-9.091270597324799e-18, 7.83319637697442e-19, 2.7114779367326236e-17, -2.1492361455310972e-17,
	-2.8811380259626426e-18,
];

let logLow = 0;

function logParts(input: number): number {
	let x = input;
	let exponent = 0;
	if (x < SMALLEST_NORMAL) {
		x *= TWO_POW_54;
		exponent = -54;
	}
	const bits = toBits(x);
	exponent += Number((bits >> 52n) & 0x7ffn) - 1023;
	let mantissa = fromBits((bits & MANTISSA_MASK) | ONE_BITS);
	if (mantissa >= 1.5) {
		mantissa *= 0.5;
		exponent++;
	}
	const step = Math.floor(mantissa * 16.0 + 0.5);
	const center = step * 0.0625;
	const index = step - 12;
	const difference = mantissa - center;
	const sumHigh = twoSum(mantissa, center);
	const sumLow = err;
	const ratio = difference / sumHigh;
	const product = twoProduct(ratio, sumHigh);
	const productError = err;
	const remainder = difference - product - productError - ratio * sumLow;
	const ratioLow = remainder / sumHigh;
	const square = ratio * ratio;
	const correction = 2.0 * ratio * square * polynomial(LOG_SERIES, square);
	let high = twoSum(2.0 * ratio, correction);
	let error = err;
	error += 2.0 * ratioLow;
	high = fastTwoSum(high, error);
	error = err;
	high = twoSum(LOG_TABLE_HIGH[index], high);
	const tableError = err;
	error += tableError + LOG_TABLE_LOW[index];
	if (exponent !== 0) {
		const whole = twoSum(exponent * LN2_A, high);
		const wholeError = err;
		error += wholeError + exponent * LN2_B + exponent * LN2_C;
		high = whole;
	}
	high = twoSum(high, error);
	logLow = err;
	return high;
}

function loggable(x: number): number | null {
	if (Number.isNaN(x) || x === Infinity) return x;
	if (x < 0.0) return NaN;
	if (x === 0.0) return -Infinity;
	return null;
}

function log(x: number): number {
	const special = loggable(x);
	if (special !== null) return special;
	const high = logParts(x);
	return high + logLow;
}

function log2(x: number): number {
	const special = loggable(x);
	if (special !== null) return special;
	const high = logParts(x);
	const low = logLow;
	const product = twoProduct(high, LOG2E_HIGH);
	let error = err;
	error += high * LOG2E_LOW + low * LOG2E_HIGH;
	return product + error;
}

// Pow.
const POW_LIMIT = 800.0;
const TWO_POW_53 = 9007199254740992.0;

const isOddInteger = (y: number): boolean =>
	Math.abs(y) < TWO_POW_53 && y === Math.floor(y) && y - 2.0 * Math.floor(y * 0.5) !== 0.0;

function pow(x: number, y: number): number {
	if (y === 0.0 || x === 1.0) return 1.0;
	if (Number.isNaN(x) || Number.isNaN(y)) return NaN;
	const odd = isOddInteger(y);
	if (x === 0.0 || isInfinity(x)) {
		const wantsInfinity = x === 0.0 ? y < 0.0 : y > 0.0;
		const magnitude = wantsInfinity ? Infinity : 0.0;
		return odd && isNegative(x) ? -magnitude : magnitude;
	}
	if (isInfinity(y)) {
		const size = Math.abs(x);
		if (size === 1.0) return 1.0;
		return size > 1.0 === y > 0.0 ? Infinity : 0.0;
	}
	const negative = x < 0.0;
	if (negative && y !== Math.floor(y)) return NaN;
	if (x === -1.0) return odd ? -1.0 : 1.0;
	const high = logParts(Math.abs(x));
	const low = logLow;
	const estimate = y * high;
	if (estimate > POW_LIMIT || estimate < -POW_LIMIT) {
		const magnitude = estimate > 0.0 ? Infinity : 0.0;
		return negative && odd ? -magnitude : magnitude;
	}
	let product = twoProduct(y, high);
	let error = err;
	error += y * low;
	product = fastTwoSum(product, error);
	error = err;
	const result = expOfParts(product, error);
	return negative && odd ? -result : result;
}

// Sin, Cos, Tan.
const TWO_OVER_PI = 0.6366197723675814;
const PIO2_0 = 1.5707963267948966;
const PIO2_1 = 6.123233995736766e-17;
const PIO2_2 = -1.4973849048591698e-33;
const PIO2_3 = 5.562271104316826e-50;
const QUARTER_TURN = 0.7853981633974483;
const TINY_ANGLE = 7.450580596923828e-9;
const HUGE_ANGLE = 1e15;
const TWO_OVER_PI_BITS = 1200n;
const FRACTION_BITS = 120n;
const TWO_OVER_PI_VALUE = BigInt(
	"0x0a2f9836e4e441529fc2757d1f534ddc0db6295993c439041fe5163abdebbc561b7246e3a424dd2e006492eea09d1921cfe1deb1cb129a73ee88235f52ebb4484e99c7026b45f7e413991d639835339f49c845f8bbdf9283b1ff897ffde05980fef2f118b5a0a6d1f6d367ecf27cb09b74f463f669e5fea2d7527bac7ebe5f17b3d0739f78a5292ea6bfb5fb11f8d5d0856033046fc7b",
);
const SIN_SERIES = [
	-0.16666666666666666, 0.008333333333333333, -0.0001984126984126984, 2.7557319223985893e-6,
	-2.505210838544172e-8, 1.6059043836821613e-10, -7.647163731819816e-13, 2.8114572543455206e-15,
	-8.22063524662433e-18, 1.9572941063391263e-20, -3.868170170630684e-23,
];
const COS_SERIES = [
	0.041666666666666664, -0.001388888888888889, 2.48015873015873e-5, -2.755731922398589e-7,
	2.08767569878681e-9, -1.1470745597729725e-11, 4.779477332387385e-14, -1.5619206968586225e-16,
	4.110317623312165e-19,
];

let kernelLow = 0;
let reducedHigh = 0;
let reducedLow = 0;

function divide(
	numerator: number,
	numeratorLow: number,
	denominator: number,
	denominatorLow: number,
): number {
	const quotient = numerator / denominator;
	const product = twoProduct(quotient, denominator);
	const productError = err;
	const remainder = numerator - product - productError + numeratorLow - quotient * denominatorLow;
	return quotient + remainder / denominator;
}

function sinKernel(high: number, low: number): number {
	const square = high * high;
	const cosine = 1.0 - square * (0.5 - square * (1.0 / 24.0));
	const correction = high * square * polynomial(SIN_SERIES, square) + low * cosine;
	const sum = twoSum(high, correction);
	kernelLow = err;
	return sum;
}

function cosKernel(high: number, low: number): number {
	const square = twoProduct(high, high);
	let squareError = err;
	squareError += 2.0 * high * low;
	const tail = square * square * polynomial(COS_SERIES, square);
	const remainder = twoSum(1.0, -(square * 0.5));
	let remainderError = err;
	remainderError += tail - squareError * 0.5;
	const sum = fastTwoSum(remainder, remainderError);
	kernelLow = err;
	return sum;
}

function subtractProduct(state: { high: number; rest: number }, turns: number, part: number): void {
	const product = twoProduct(turns, part);
	const productError = err;
	state.high = twoSum(state.high, -product);
	const firstError = err;
	state.high = twoSum(state.high, -productError);
	const secondError = err;
	state.rest += firstError + secondError;
}

function reduceByParts(x: number): number {
	const turns = Math.floor(x * TWO_OVER_PI + 0.5);
	const state = { high: x, rest: 0.0 };
	subtractProduct(state, turns, PIO2_0);
	subtractProduct(state, turns, PIO2_1);
	subtractProduct(state, turns, PIO2_2);
	subtractProduct(state, turns, PIO2_3);
	reducedHigh = fastTwoSum(state.high, state.rest);
	reducedLow = err;
	return Number(BigInt(turns) & 3n);
}

const bitLength = (v: bigint): number => (v === 0n ? 0 : v.toString(2).length);
let bigLow = 0;

function bigToDouble(value: bigint): number {
	const length = bitLength(value);
	const shift = Math.max(0, length - 53);
	const top = value >> BigInt(shift);
	const rest = value - (top << BigInt(shift));
	const restLength = bitLength(rest);
	const restShift = Math.max(0, restLength - 53);
	const unit = powerOfTwo(-Number(FRACTION_BITS) + shift);
	bigLow = Number(rest >> BigInt(restShift)) * powerOfTwo(-Number(FRACTION_BITS) + restShift);
	return Number(top) * unit;
}

function reduceHuge(x: number): number {
	const bits = toBits(Math.abs(x));
	const mantissa = (bits & MANTISSA_MASK) | (1n << 52n);
	const exponent = Number((bits >> 52n) & 0x7ffn) - 1075;
	const scaled = (mantissa * TWO_OVER_PI_VALUE) << BigInt(exponent);
	let fraction =
		(scaled & ((1n << TWO_OVER_PI_BITS) - 1n)) >> (TWO_OVER_PI_BITS - FRACTION_BITS);
	let quadrant = Number((scaled >> TWO_OVER_PI_BITS) & 3n);
	const half = 1n << (FRACTION_BITS - 1n);
	if (fraction >= half) {
		quadrant = (quadrant + 1) & 3;
		fraction -= 1n << FRACTION_BITS;
	}
	const negative = fraction < 0n;
	const fractionHigh = bigToDouble(negative ? -fraction : fraction);
	const fractionLow = bigLow;
	const product = twoProduct(fractionHigh, PIO2_0);
	let error = err;
	error += fractionHigh * PIO2_1 + fractionLow * PIO2_0;
	let high = fastTwoSum(product, error);
	let low = err;
	if (negative) {
		high = -high;
		low = -low;
	}
	if (x < 0.0) {
		high = -high;
		low = -low;
		quadrant = (4 - quadrant) & 3;
	}
	reducedHigh = high;
	reducedLow = low;
	return quadrant;
}

function reduceAngle(x: number): number {
	const size = Math.abs(x);
	if (size <= QUARTER_TURN) {
		reducedHigh = x;
		reducedLow = 0.0;
		return 0;
	}
	return size < HUGE_ANGLE ? reduceByParts(x) : reduceHuge(x);
}

const isFinite_ = (x: number): boolean => !Number.isNaN(x) && !isInfinity(x);

function sin(x: number): number {
	if (!isFinite_(x)) return NaN;
	if (Math.abs(x) < TINY_ANGLE) return x;
	const quadrant = reduceAngle(x);
	const high = reducedHigh;
	const low = reducedLow;
	switch (quadrant) {
		case 0:
			return sinKernel(high, low);
		case 1:
			return cosKernel(high, low);
		case 2:
			return -sinKernel(high, low);
		default:
			return -cosKernel(high, low);
	}
}

function cos(x: number): number {
	if (!isFinite_(x)) return NaN;
	if (Math.abs(x) < TINY_ANGLE) return 1.0;
	const quadrant = reduceAngle(x);
	const high = reducedHigh;
	const low = reducedLow;
	switch (quadrant) {
		case 0:
			return cosKernel(high, low);
		case 1:
			return -sinKernel(high, low);
		case 2:
			return -cosKernel(high, low);
		default:
			return sinKernel(high, low);
	}
}

function tan(x: number): number {
	if (!isFinite_(x)) return NaN;
	if (Math.abs(x) < TINY_ANGLE) return x;
	const quadrant = reduceAngle(x);
	const high = reducedHigh;
	const low = reducedLow;
	const sine = sinKernel(high, low);
	const sineLow = kernelLow;
	const cosine = cosKernel(high, low);
	const cosineLow = kernelLow;
	return (quadrant & 1) === 0
		? divide(sine, sineLow, cosine, cosineLow)
		: divide(-cosine, -cosineLow, sine, sineLow);
}

// Atan, Atan2.
const PI_0 = 3.141592653589793;
const PI_1 = 1.2246467991473532e-16;
const THREE_QUARTER_PI = 2.356194490192345;
const SMALL_ARCTAN_INPUT = 0.0625;
const ATAN_SERIES = [
	-0.3333333333333333, 0.2, -0.14285714285714285, 0.1111111111111111, -0.09090909090909091,
	0.07692307692307693, -0.06666666666666667, 0.058823529411764705,
];
const ATAN_TABLE_HIGH = [
	0.12435499454676144, 0.24497866312686414, 0.35877067027057225, 0.4636476090008061,
	0.5585993153435624, 0.6435011087932844, 0.7188299996216245, 0.7853981633974483,
];
const ATAN_TABLE_LOW = [
	-3.1253241424539383e-18, 1.0698755618734451e-17, -2.4623815582638635e-17,
	2.2698777452961687e-17, -5.4556305485916264e-18, 1.5834785051444286e-17,
	-2.1478388444456983e-17, 3.061616997868383e-17,
];

let arctanLow = 0;

function arctanOfUnit(a: number): number {
	if (a < SMALL_ARCTAN_INPUT) {
		const square = a * a;
		arctanLow = 0.0;
		return a + a * square * polynomial(ATAN_SERIES, square);
	}
	const step = Math.floor(a * 8.0 + 0.5);
	const center = step * 0.125;
	const difference = a - center;
	const product = twoProduct(a, center);
	let productError = err;
	const denominator = twoSum(1.0, product);
	let denominatorError = err;
	denominatorError += productError;
	const ratio = difference / denominator;
	const check = twoProduct(ratio, denominator);
	const checkError = err;
	const remainder = difference - check - checkError - ratio * denominatorError;
	const ratioLow = remainder / denominator;
	const ratioSquare = ratio * ratio;
	const correction = ratio * ratioSquare * polynomial(ATAN_SERIES, ratioSquare);
	const index = step - 1;
	const high = twoSum(ATAN_TABLE_HIGH[index], ratio);
	arctanLow = err;
	arctanLow += ATAN_TABLE_LOW[index] + (ratioLow + correction);
	return high;
}

function atan(x: number): number {
	if (Number.isNaN(x) || x === 0.0) return x;
	const size = Math.abs(x);
	let result: number;
	if (size > 1.0) {
		const high = arctanOfUnit(1.0 / size);
		const low = arctanLow;
		const difference = twoSum(PIO2_0, -high);
		const error = err;
		result = difference + (error + (PIO2_1 - low));
	} else {
		const high = arctanOfUnit(size);
		result = high + arctanLow;
	}
	return copySign(result, x);
}

function fromEast(steep: boolean, high: number, low: number): number {
	if (!steep) return high + low;
	const difference = twoSum(PIO2_0, -high);
	const error = err;
	return difference + (error + (PIO2_1 - low));
}

function fromWest(steep: boolean, high: number, low: number): number {
	if (steep) {
		const sum = twoSum(PIO2_0, high);
		const sumError = err;
		return sum + (sumError + (PIO2_1 + low));
	}
	const difference = twoSum(PI_0, -high);
	const error = err;
	return difference + (error + (PI_1 - low));
}

function atan2OfInfinity(y: number, x: number): number {
	if (isInfinity(y) && isInfinity(x)) {
		return copySign(x > 0.0 ? QUARTER_TURN : THREE_QUARTER_PI, y);
	}
	if (isInfinity(y)) return copySign(PIO2_0, y);
	return x > 0.0 ? copySign(0.0, y) : copySign(PI_0, y);
}

function atan2(y: number, x: number): number {
	if (Number.isNaN(x) || Number.isNaN(y)) return NaN;
	if (y === 0.0) return isNegative(x) ? copySign(PI_0, y) : y;
	if (x === 0.0) return copySign(PIO2_0, y);
	if (isInfinity(y) || isInfinity(x)) return atan2OfInfinity(y, x);
	const sizeX = Math.abs(x);
	const sizeY = Math.abs(y);
	const steep = sizeY > sizeX;
	const high = steep ? arctanOfUnit(sizeX / sizeY) : arctanOfUnit(sizeY / sizeX);
	const low = arctanLow;
	const result = x > 0.0 ? fromEast(steep, high, low) : fromWest(steep, high, low);
	return copySign(result, y);
}

// Deterministic inputs: splitmix64 on BigInt.
const MASK = (1n << 64n) - 1n;
const u64 = (x: bigint): bigint => BigInt.asUintN(64, x);

class Stream {
	state: bigint;
	constructor(seed: bigint) {
		this.state = seed;
	}
	unit(): number {
		this.state = u64(this.state + 0x9e3779b97f4a7c15n);
		let z = this.state;
		z = u64((z ^ (z >> 30n)) * 0xbf58476d1ce4e5b9n);
		z = u64((z ^ (z >> 27n)) * 0x94d049bb133111ebn);
		z = z ^ (z >> 31n);
		return Number(z >> 11n) * (1.0 / 9007199254740992.0);
	}
	between(min: number, max: number): number {
		return min + (max - min) * this.unit();
	}
	// A positive number with a uniformly chosen binary exponent.
	scaled(minExponent: number, maxExponent: number): number {
		const exponent = Math.floor(minExponent + (maxExponent - minExponent) * this.unit());
		return (1.0 + this.unit()) * powerOfTwo(exponent);
	}
}

const SAMPLES_SHOWN = 6;
const HASH_SAMPLES = 20000;
const HUGE_HASH_SAMPLES = 1500;

function hex(x: number): string {
	return Number.isNaN(x) ? "nan" : BigInt.asUintN(64, toBits(x)).toString(16).padStart(16, "0");
}

function foldInto(hash: bigint, x: number): bigint {
	const bits = Number.isNaN(x) ? 0x7ff8000000000000n : toBits(x);
	return u64((hash ^ bits) * 1099511628211n);
}

const SPECIALS = [
	0.0, -0.0, 1.0, -1.0, 0.5, -0.5, 2.0, 3.0, -3.0, 10.0, 1e-300, 1e-310, 5e-324, 709.78, 710.0, -745.0,
	-746.0, 1024.0, -1075.0, 1e9, 1e10, 1e22, 1e300, 1.5707963267948966, 3.141592653589793,
	1.7976931348623157e308, Infinity, -Infinity, NaN,
];

type Unary = (x: number) => number;
type Binary = (a: number, b: number) => number;

const lines: string[] = [];

function unary(name: string, f: Unary, sample: (s: Stream) => number, huge = false): void {
	const shown = new Stream(0x1234n);
	for (let i = 0; i < SAMPLES_SHOWN; i++) {
		lines.push(`${name}.${i}=${hex(f(sample(shown)))}`);
	}
	const stream = new Stream(0x5678n);
	let hash = 0xcbf29ce484222325n;
	const count = huge ? HUGE_HASH_SAMPLES : HASH_SAMPLES;
	for (let i = 0; i < count; i++) {
		hash = foldInto(hash, f(sample(stream)));
	}
	lines.push(`${name}.hash=${hash.toString(16)}`);
	if (!huge) {
		let specials = 0xcbf29ce484222325n;
		for (const x of SPECIALS) specials = foldInto(specials, f(x));
		lines.push(`${name}.specials=${specials.toString(16)}`);
	}
}

function binary(name: string, f: Binary, sample: (s: Stream) => [number, number]): void {
	const shown = new Stream(0x9abcn);
	for (let i = 0; i < SAMPLES_SHOWN; i++) {
		const [a, b] = sample(shown);
		lines.push(`${name}.${i}=${hex(f(a, b))}`);
	}
	const stream = new Stream(0xdef0n);
	let hash = 0xcbf29ce484222325n;
	for (let i = 0; i < HASH_SAMPLES; i++) {
		const [a, b] = sample(stream);
		hash = foldInto(hash, f(a, b));
	}
	lines.push(`${name}.hash=${hash.toString(16)}`);
	let specials = 0xcbf29ce484222325n;
	for (const a of SPECIALS) for (const b of SPECIALS) specials = foldInto(specials, f(a, b));
	lines.push(`${name}.specials=${specials.toString(16)}`);
}

const signed = (s: Stream, value: number): number => (s.unit() < 0.5 ? value : -value);

unary("exp", exp, (s) => s.between(-700, 700));
unary("exp2", exp2, (s) => s.between(-1000, 1000));
unary("log", log, (s) => s.scaled(-300, 300));
unary("log2", log2, (s) => s.scaled(-300, 300));
unary("sin", sin, (s) => s.between(-10000, 10000));
unary("cos", cos, (s) => s.between(-10000, 10000));
unary("tan", tan, (s) => s.between(-10000, 10000));
unary("sinHuge", sin, (s) => signed(s, s.scaled(30, 1000)), true);
unary("cosHuge", cos, (s) => signed(s, s.scaled(30, 1000)), true);
unary("tanHuge", tan, (s) => signed(s, s.scaled(30, 1000)), true);
unary("atan", atan, (s) => s.between(-1000, 1000));
unary("atanWide", atan, (s) => signed(s, s.scaled(-60, 60)));
binary("atan2", atan2, (s) => [s.between(-100, 100), s.between(-100, 100)]);
binary("pow", pow, (s) => [s.between(0.01, 100), s.between(-30, 30)]);
binary("powNegative", pow, (s) => [-s.between(0.01, 100), Math.floor(s.between(-20, 20))]);

console.log(lines.join("\n"));
