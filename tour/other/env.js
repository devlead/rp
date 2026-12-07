// Prints Node.js and Rex related environment details.
const rexKeys = Object.keys(process.env).filter((key) => key.startsWith("REX_"));

console.log(`Node ${process.version} on ${process.platform}/${process.arch}`);
console.log(`Rex variables: ${rexKeys.length}`);

for (const key of rexKeys.sort()) {
  console.log(`  ${key}=${process.env[key]}`);
}
