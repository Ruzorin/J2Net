package demo

data class Point(val x: Int, val y: Int) { fun dist2() = x * x + y * y }
sealed interface Shape
data class Circle(val r: Double) : Shape
data class Rect(val w: Double, val h: Double) : Shape
fun area(s: Shape): Double = when (s) { is Circle -> Math.PI * s.r * s.r; is Rect -> s.w * s.h }

fun main() {
    val pts = (1..10).map { Point(it, it * 2) }.filter { it.dist2() % 3 != 0 }
    println(pts)
    println(pts.groupBy { it.x % 3 }.mapValues { (_, v) -> v.sumOf { it.y } })
    val m = hashMapOf<String, Int>(); for (w in "the quick brown fox jumps over the lazy dog the end".split(" ")) m[w] = (m[w] ?: 0) + 1
    println(m)
    println(listOf(Circle(1.0), Rect(2.0, 3.5)).map { "%.3f".format(area(it)) })
    val s = buildString { for (i in 1..5) append(i).append(if (i < 5) "," else "") }
    println(s + " " + s.reversed() + " " + "kotlin".uppercase())
    println(sequenceOf(3, 1, 2).sorted().toList() + (1..4).fold(0) { a, b -> a * 10 + b })
}
